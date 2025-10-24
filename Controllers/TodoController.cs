using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using TodoAPI.Models;
using TodoAPI.Data;
using TodoAPI.Exceptions;
using TodoAPI.Services;
using TodoAPI.Hubs;
using Microsoft.AspNetCore.SignalR;
using System.Text.Json;

namespace TodoAPI.Controllers;

/// <summary>
/// 할 일 관리를 위한 API 컨트롤러
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize] // JWT 인증 필요
public class TodoController : ControllerBase
{
    private readonly TodoDbContext _context;
    private readonly ILogger<TodoController> _logger;
    private readonly IPagingService _pagingService;
    private readonly INotificationService _notificationService;
    private readonly IHubContext<NotificationHub, INotificationHubClient> _hubContext;

    public TodoController(TodoDbContext context, ILogger<TodoController> logger, IPagingService pagingService, 
        INotificationService notificationService, IHubContext<NotificationHub, INotificationHubClient> hubContext)
    {
        _context = context;
        _logger = logger;
        _pagingService = pagingService;
        _notificationService = notificationService;
        _hubContext = hubContext;
    }

    /// <summary>
    /// 현재 인증된 사용자의 ID를 가져옵니다
    /// </summary>
    /// <returns>사용자 ID</returns>
    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var userId))
        {
            throw new UnauthorizedAccessException("인증이 필요합니다.");
        }
        return userId;
    }

    /// <summary>
    /// 모든 할 일을 조회합니다 (필터링 + 페이징 지원)
    /// </summary>
    /// <param name="request">페이징 및 필터링 요청</param>
    /// <returns>페이징된 할 일 목록</returns>
    /// <response code="200">성공적으로 할 일 목록을 반환합니다</response>
    /// <example>
    /// GET /api/todo?page=1&amp;pageSize=10&amp;sortBy=title&amp;sortDirection=asc
    /// GET /api/todo?category=1&amp;priority=3&amp;isCompleted=false&amp;page=1&amp;pageSize=5
    /// </example>
    [HttpGet]
    public async Task<ActionResult<PagedResponse<TodoResponse>>> GetAllTodos([FromQuery] TodoPagingRequest request)
    {
        var currentUserId = GetCurrentUserId();
        var currentUser = await _context.Users.FindAsync(currentUserId);
        var isAdmin = currentUser?.Role == UserRole.Admin;
        
        _logger.LogInformation($"Todo 페이징 조회 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}, 페이지: {request.Page}, 크기: {request.PageSize}, 정렬: {request.SortBy} {request.SortDirection}");
        
        // 관리자는 모든 Todo를 볼 수 있고, 일반 사용자는 자신의 Todo만 볼 수 있음
        var query = isAdmin 
            ? _context.Todos.Include(t => t.User)
            : _context.Todos.Where(t => t.UserId == currentUserId);
        
        // 필터링 적용
        query = ApplyFilters(query, request);
        
        // 페이징 적용
        var pagedResult = await _pagingService.GetPagedDataAsync(query, request);
        
        // TodoResponse로 변환
        var todoResponses = pagedResult.Data.Select(todo => new TodoResponse
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            Status = todo.Status,
            StatusName = GetStatusName(todo.Status),
            Category = todo.Category,
            CategoryName = GetCategoryName(todo.Category),
            Priority = todo.Priority,
            PriorityName = GetPriorityName(todo.Priority),
            StartDate = todo.StartDate,
            DueDate = todo.DueDate,
            Tags = todo.Tags,
            TagList = todo.TagList,
            CreatedAt = todo.CreatedAt,
            UpdatedAt = todo.UpdatedAt,
            UserId = todo.UserId,
            UserName = isAdmin && todo.User != null ? todo.User.Username : null
        }).ToList();

        var response = new PagedResponse<TodoResponse>
        {
            Data = todoResponses,
            Page = pagedResult.Page,
            PageSize = pagedResult.PageSize,
            TotalCount = pagedResult.TotalCount,
            TotalPages = pagedResult.TotalPages,
            HasPreviousPage = pagedResult.HasPreviousPage,
            HasNextPage = pagedResult.HasNextPage,
            SortBy = pagedResult.SortBy,
            SortDirection = pagedResult.SortDirection
        };

        return Ok(response);
    }

    /// <summary>
    /// 필터링을 적용합니다
    /// </summary>
    private static IQueryable<Todo> ApplyFilters(IQueryable<Todo> query, TodoPagingRequest request)
    {
        // 카테고리 필터링
        if (request.Category.HasValue)
        {
            query = query.Where(t => t.Category == request.Category.Value);
        }

        // 우선순위 필터링
        if (request.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == request.Priority.Value);
        }

        // 완료 상태 필터링
        if (request.IsCompleted.HasValue)
        {
            query = query.Where(t => t.IsCompleted == request.IsCompleted.Value);
        }

        // 상태 필터링
        if (request.Status.HasValue)
        {
            query = query.Where(t => t.Status == request.Status.Value);
        }

        // 마감일 범위 필터링
        if (request.DueDateFrom.HasValue)
        {
            query = query.Where(t => t.DueDate >= request.DueDateFrom.Value);
        }

        if (request.DueDateTo.HasValue)
        {
            query = query.Where(t => t.DueDate <= request.DueDateTo.Value);
        }

        // 검색어 필터링 (제목 또는 설명)
        if (!string.IsNullOrEmpty(request.SearchTerm))
        {
            query = query.Where(t => t.Title.Contains(request.SearchTerm) ||
                                   (t.Description != null && t.Description.Contains(request.SearchTerm)));
        }

        // 태그 필터링
        if (!string.IsNullOrEmpty(request.Tags))
        {
            var tagList = request.Tags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                     .Select(tag => tag.Trim())
                                     .ToList();

            query = query.Where(t => t.Tags != null &&
                                   tagList.Any(tag => t.Tags.Contains(tag)));
        }

        return query;
    }

    /// <summary>
    /// 특정 ID의 할 일을 조회합니다
    /// </summary>
    /// <param name="id">조회할 할 일의 ID</param>
    /// <returns>해당 ID의 할 일 정보</returns>
    /// <response code="200">성공적으로 할 일을 반환합니다</response>
    /// <response code="404">해당 ID의 할 일을 찾을 수 없습니다</response>
    [HttpGet("{id}")]
    public async Task<ActionResult<TodoResponse>> GetTodo(int id)
    {
        var currentUserId = GetCurrentUserId();
        var currentUser = await _context.Users.FindAsync(currentUserId);
        var isAdmin = currentUser?.Role == UserRole.Admin;
        
        _logger.LogInformation($"Todo ID {id} 조회 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}");
        
        // 관리자는 모든 Todo를 조회할 수 있고, 일반 사용자는 자신의 Todo만 조회할 수 있음
        var todo = isAdmin 
            ? await _context.Todos.FirstOrDefaultAsync(t => t.Id == id)
            : await _context.Todos.FirstOrDefaultAsync(t => t.Id == id && t.UserId == currentUserId);
            
        if (todo == null)
        {
            throw new NotFoundException("Todo", id);
        }

        var response = new TodoResponse
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            Status = todo.Status,
            StatusName = GetStatusName(todo.Status),
            Category = todo.Category,
            CategoryName = GetCategoryName(todo.Category),
            Priority = todo.Priority,
            PriorityName = GetPriorityName(todo.Priority),
            StartDate = todo.StartDate,
            DueDate = todo.DueDate,
            Tags = todo.Tags,
            TagList = todo.TagList,
            CreatedAt = todo.CreatedAt,
            UpdatedAt = todo.UpdatedAt
        };

        return Ok(response);
    }

    /// <summary>
    /// 새로운 할 일을 생성합니다
    /// </summary>
    /// <param name="request">생성할 할 일의 정보</param>
    /// <returns>생성된 할 일 정보</returns>
    /// <response code="201">성공적으로 할 일을 생성했습니다</response>
    /// <response code="400">잘못된 요청 데이터입니다</response>
    [HttpPost]
    public async Task<ActionResult<TodoResponse>> CreateTodo([FromBody] CreateTodoRequest request)
    {
        var currentUserId = GetCurrentUserId();
        _logger.LogInformation($"새 Todo 생성 요청: {request.Title} - 사용자: {currentUserId}");
        
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var todo = new Todo
        {
            Title = request.Title,
            Description = request.Description,
            IsCompleted = false,
            Status = request.Status,
            Category = request.Category,
            Priority = request.Priority,
            StartDate = request.StartDate,
            DueDate = request.DueDate,
            Tags = request.Tags,
            UserId = currentUserId,
            CreatedAt = DateTime.Now
        };

        _context.Todos.Add(todo);
        await _context.SaveChangesAsync();

        var response = new TodoResponse
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            Status = todo.Status,
            StatusName = GetStatusName(todo.Status),
            Category = todo.Category,
            CategoryName = GetCategoryName(todo.Category),
            Priority = todo.Priority,
            PriorityName = GetPriorityName(todo.Priority),
            StartDate = todo.StartDate,
            DueDate = todo.DueDate,
            Tags = todo.Tags,
            TagList = todo.TagList,
            CreatedAt = todo.CreatedAt,
            UpdatedAt = todo.UpdatedAt
        };

        // 알림 생성 및 실시간 전송
        try
        {
            await _notificationService.SendTodoCreatedNotificationAsync(todo.Id, currentUserId);
            
            // SignalR을 통한 실시간 알림
            await _hubContext.Clients.Group($"User_{currentUserId}").TodoCreated(new TodoUpdateMessage
            {
                TodoId = todo.Id,
                Title = todo.Title,
                Action = "created",
                Timestamp = DateTime.Now
            });

            // 마감일이 설정된 경우 즉시 마감일 체크
            if (todo.DueDate.HasValue)
            {
                _logger.LogInformation($"Todo 생성 후 마감일 체크 시작 - Todo ID: {todo.Id}, 마감일: {todo.DueDate}");
                await _notificationService.CheckDueDateRemindersAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Todo 생성 알림 전송 실패 - Todo ID: {todo.Id}");
        }

        return CreatedAtAction(nameof(GetTodo), new { id = todo.Id }, response);
    }

    // PUT: api/todo/{id} - Todo 수정
    [HttpPut("{id}")]
    public async Task<ActionResult<TodoResponse>> UpdateTodo(int id, [FromBody] UpdateTodoRequest request)
    {
        var currentUserId = GetCurrentUserId();
        _logger.LogInformation($"Todo ID {id} 수정 요청 - 사용자: {currentUserId}");
        
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var todo = await _context.Todos
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == currentUserId);
        if (todo == null)
        {
            throw new NotFoundException("Todo", id);
        }

        todo.Title = request.Title;
        todo.Description = request.Description;
        todo.IsCompleted = request.IsCompleted;
        todo.Status = request.Status;
        todo.Category = request.Category;
        todo.Priority = request.Priority;
        todo.StartDate = request.StartDate;
        todo.DueDate = request.DueDate;
        todo.Tags = request.Tags;
        todo.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();

        var response = new TodoResponse
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            Status = todo.Status,
            StatusName = GetStatusName(todo.Status),
            Category = todo.Category,
            CategoryName = GetCategoryName(todo.Category),
            Priority = todo.Priority,
            PriorityName = GetPriorityName(todo.Priority),
            StartDate = todo.StartDate,
            DueDate = todo.DueDate,
            Tags = todo.Tags,
            TagList = todo.TagList,
            CreatedAt = todo.CreatedAt,
            UpdatedAt = todo.UpdatedAt
        };

        // 알림 생성 및 실시간 전송
        try
        {
            await _notificationService.SendTodoUpdatedNotificationAsync(todo.Id, currentUserId);
            
            // SignalR을 통한 실시간 알림
            await _hubContext.Clients.Group($"User_{currentUserId}").TodoUpdated(new TodoUpdateMessage
            {
                TodoId = todo.Id,
                Title = todo.Title,
                Action = "updated",
                Timestamp = DateTime.Now
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Todo 수정 알림 전송 실패 - Todo ID: {todo.Id}");
        }

        return Ok(response);
    }

    // DELETE: api/todo/{id} - Todo 삭제
    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteTodo(int id)
    {
        var currentUserId = GetCurrentUserId();
        _logger.LogInformation($"Todo ID {id} 삭제 요청 - 사용자: {currentUserId}");

        var todo = await _context.Todos
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == currentUserId);
        if (todo == null)
        {
            throw new NotFoundException("Todo", id);
        }

        _context.Todos.Remove(todo);
        await _context.SaveChangesAsync();
        
        return NoContent();
    }

    /// <summary>
    /// 할 일의 완료 상태를 토글합니다
    /// </summary>
    /// <param name="id">상태를 변경할 할 일의 ID</param>
    /// <returns>변경된 할 일 정보</returns>
    /// <response code="200">성공적으로 상태를 변경했습니다</response>
    /// <response code="404">해당 ID의 할 일을 찾을 수 없습니다</response>
    [HttpPatch("{id}/complete")]
    public async Task<ActionResult<TodoResponse>> ToggleComplete(int id)
    {
        var currentUserId = GetCurrentUserId();
        var currentUser = await _context.Users.FindAsync(currentUserId);
        var isAdmin = currentUser?.Role == UserRole.Admin;
        
        _logger.LogInformation($"Todo ID {id} 완료 상태 토글 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}");
        
        // 관리자는 모든 Todo를 토글할 수 있고, 일반 사용자는 자신의 Todo만 토글할 수 있음
        var todo = isAdmin 
            ? await _context.Todos.FirstOrDefaultAsync(t => t.Id == id)
            : await _context.Todos.FirstOrDefaultAsync(t => t.Id == id && t.UserId == currentUserId);
            
        if (todo == null)
        {
            throw new NotFoundException("Todo", id);
        }

        todo.IsCompleted = !todo.IsCompleted;
        todo.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();

        var response = new TodoResponse
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            Status = todo.Status,
            StatusName = GetStatusName(todo.Status),
            Category = todo.Category,
            CategoryName = GetCategoryName(todo.Category),
            Priority = todo.Priority,
            PriorityName = GetPriorityName(todo.Priority),
            StartDate = todo.StartDate,
            DueDate = todo.DueDate,
            Tags = todo.Tags,
            TagList = todo.TagList,
            CreatedAt = todo.CreatedAt,
            UpdatedAt = todo.UpdatedAt
        };

        // 완료 상태 변경 시 알림 생성 및 실시간 전송
        try
        {
            if (todo.IsCompleted)
            {
                await _notificationService.SendTodoCompletedNotificationAsync(todo.Id, todo.UserId);
                
                // SignalR을 통한 실시간 알림
                await _hubContext.Clients.Group($"User_{todo.UserId}").TodoCompleted(new TodoUpdateMessage
                {
                    TodoId = todo.Id,
                    Title = todo.Title,
                    Action = "completed",
                    Timestamp = DateTime.Now
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Todo 완료 알림 전송 실패 - Todo ID: {todo.Id}");
        }

        return Ok(response);
    }
    
    /// <summary>
    /// 고급 검색을 수행합니다 (복합 필터링)
    /// </summary>
    /// <param name="filter">검색 필터 조건</param>
    /// <returns>검색 결과 할 일 목록</returns>
    /// <response code="200">성공적으로 검색 결과를 반환합니다</response>
    /// <example>
    /// GET /api/todo/search?category=1&amp;priority=3&amp;isCompleted=false&amp;searchTerm=프로젝트
    /// </example>
    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<TodoResponse>>> SearchTodos([FromQuery] TodoFilterRequest filter)
    {
        var currentUserId = GetCurrentUserId();
        _logger.LogInformation($"고급 검색 요청 - 사용자: {currentUserId}, 필터: {System.Text.Json.JsonSerializer.Serialize(filter)}");
        
        var query = _context.Todos.Where(t => t.UserId == currentUserId);
        
        // 카테고리 필터링
        if (filter.Category.HasValue)
        {
            query = query.Where(t => t.Category == filter.Category.Value);
        }
        
        // 우선순위 필터링
        if (filter.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == filter.Priority.Value);
        }
        
        // 완료 상태 필터링
        if (filter.IsCompleted.HasValue)
        {
            query = query.Where(t => t.IsCompleted == filter.IsCompleted.Value);
        }
        
        // 상태 필터링
        if (filter.Status.HasValue)
        {
            query = query.Where(t => t.Status == filter.Status.Value);
        }
        
        // 마감일 범위 필터링
        if (filter.DueDateFrom.HasValue)
        {
            query = query.Where(t => t.DueDate >= filter.DueDateFrom.Value);
        }
        
        if (filter.DueDateTo.HasValue)
        {
            query = query.Where(t => t.DueDate <= filter.DueDateTo.Value);
        }
        
        // 검색어 필터링
        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            query = query.Where(t => t.Title.Contains(filter.SearchTerm) || 
                                   (t.Description != null && t.Description.Contains(filter.SearchTerm)));
        }
        
        // 태그 필터링
        if (!string.IsNullOrEmpty(filter.Tags))
        {
            var tagList = filter.Tags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                   .Select(tag => tag.Trim())
                                   .ToList();
            
            query = query.Where(t => t.Tags != null && 
                                   tagList.Any(tag => t.Tags.Contains(tag)));
        }
        
        var todos = await query.ToListAsync();
        
        var response = todos.Select(t => new TodoResponse
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            IsCompleted = t.IsCompleted,
            Status = t.Status,
            StatusName = GetStatusName(t.Status),
            Category = t.Category,
            CategoryName = GetCategoryName(t.Category),
            Priority = t.Priority,
            PriorityName = GetPriorityName(t.Priority),
            DueDate = t.DueDate,
            Tags = t.Tags,
            TagList = t.TagList,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt
        }).ToList();

        return Ok(response);
    }
    
    /// <summary>
    /// 할 일 통계 정보를 조회합니다
    /// </summary>
    /// <returns>전체 통계, 카테고리별 통계, 우선순위별 통계, 지연된 할 일 수 등</returns>
    /// <response code="200">성공적으로 통계 정보를 반환합니다</response>
    [HttpGet("stats")]
    public async Task<ActionResult<object>> GetTodoStats()
    {
        var currentUserId = GetCurrentUserId();
        var currentUser = await _context.Users.FindAsync(currentUserId);
        var isAdmin = currentUser?.Role == UserRole.Admin;
        
        _logger.LogInformation($"Todo 통계 조회 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}");
        
        // 관리자는 모든 Todo를 볼 수 있고, 일반 사용자는 자신의 Todo만 볼 수 있음
        var userTodos = isAdmin 
            ? _context.Todos
            : _context.Todos.Where(t => t.UserId == currentUserId);
        
        var totalTodos = await userTodos.CountAsync();
        var completedTodos = await userTodos.CountAsync(t => t.IsCompleted);
        var pendingTodos = totalTodos - completedTodos;
        
        // 상태별 통계 추가
        var notStartedTodos = await userTodos.CountAsync(t => t.Status == TodoStatus.NotStarted);
        var inProgressTodos = await userTodos.CountAsync(t => t.Status == TodoStatus.InProgress);
        var completedStatusTodos = await userTodos.CountAsync(t => t.Status == TodoStatus.Completed);
        var onHoldTodos = await userTodos.CountAsync(t => t.Status == TodoStatus.OnHold);
        
        var categoryStats = await userTodos
            .GroupBy(t => t.Category)
            .Select(g => new
            {
                Category = g.Key,
                CategoryName = GetCategoryName(g.Key),
                Count = g.Count(),
                Completed = g.Count(t => t.IsCompleted)
            })
            .ToListAsync();

        var priorityStats = await userTodos
            .GroupBy(t => t.Priority)
            .Select(g => new
            {
                Priority = g.Key,
                PriorityName = GetPriorityName(g.Key),
                Count = g.Count(),
                Completed = g.Count(t => t.IsCompleted)
            })
            .ToListAsync();

        var overdueTodos = await userTodos
            .CountAsync(t => t.DueDate.HasValue && t.DueDate < DateTime.Now && !t.IsCompleted);
        
        var stats = new
        {
            Total = totalTodos,
            Completed = completedTodos,
            Pending = pendingTodos,
            CompletionRate = totalTodos > 0 ? Math.Round((double)completedTodos / totalTodos * 100, 2) : 0,
            Overdue = overdueTodos,
            // 상태별 통계 추가
            NotStarted = notStartedTodos,
            InProgress = inProgressTodos,
            CompletedStatus = completedStatusTodos,
            OnHold = onHoldTodos,
            CategoryStats = categoryStats,
            PriorityStats = priorityStats
        };
        
        return Ok(stats);
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<object>> GetDashboardStats()
    {
        var currentUserId = GetCurrentUserId();
        var currentUser = await _context.Users.FindAsync(currentUserId);
        var isAdmin = currentUser?.Role == UserRole.Admin;
        
        _logger.LogInformation($"대시보드 통계 조회 요청 - 사용자: {currentUserId}, 관리자: {isAdmin}");
        
        // 관리자는 모든 Todo를 볼 수 있고, 일반 사용자는 자신의 Todo만 볼 수 있음
        var userTodos = isAdmin 
            ? _context.Todos
            : _context.Todos.Where(t => t.UserId == currentUserId);
        
        // 1. 진행 상태 비율 그래프 (원형 차트)
        var statusStats = await userTodos
            .GroupBy<Todo, int>(t => t.IsCompleted ? 3 : (int)t.Status) // 완료된 것은 3으로, 그 외는 원래 상태
            .Select(g => new
            {
                Status = g.Key,
                StatusName = g.Key == 3 ? "완료" : GetStatusName((TodoStatus)g.Key),
                Count = g.Count(),
                Percentage = 0.0 // 프론트엔드에서 계산
            })
            .ToListAsync();

        // 2. 우선순위별 분포 그래프 (막대 차트)
        var priorityStats = await userTodos
            .GroupBy(t => t.Priority)
            .Select(g => new
            {
                Priority = g.Key,
                PriorityName = GetPriorityName(g.Key),
                Count = g.Count()
            })
            .OrderBy(p => p.Priority)
            .ToListAsync();

        // 3. 마감 임박 Todo 목록 (3일 이내)
        var upcomingTodos = await userTodos
            .Where(t => t.DueDate.HasValue && 
                       t.DueDate >= DateTime.Now && 
                       t.DueDate <= DateTime.Now.AddDays(3) && 
                       !t.IsCompleted)
            .OrderBy(t => t.DueDate)
            .Take(10)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.DueDate,
                t.Priority,
                PriorityName = GetPriorityName(t.Priority),
                DaysLeft = (int)(t.DueDate.Value - DateTime.Now).TotalDays
            })
            .ToListAsync();

        // 4. 사용자별 Todo 수 (관리자용)
        object userStats;
        if (isAdmin)
        {
            userStats = await _context.Users
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    u.FirstName,
                    u.LastName,
                    TodoCount = _context.Todos.Count(t => t.UserId == u.Id),
                    CompletedCount = _context.Todos.Count(t => t.UserId == u.Id && t.IsCompleted)
                })
                .ToListAsync();
        }
        else
        {
            userStats = new List<object>();
        }

        // 5. 최근 추가된 Todo / 최근 완료된 Todo 리스트
        var recentTodos = await userTodos
            .OrderByDescending(t => t.CreatedAt)
            .Take(5)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.CreatedAt,
                t.Status,
                StatusName = GetStatusName(t.Status),
                t.UserId,
                UserName = isAdmin && t.User != null ? t.User.Username : null
            })
            .ToListAsync();

        var recentlyCompletedTodos = await userTodos
            .Where(t => t.IsCompleted)
            .OrderByDescending(t => t.UpdatedAt)
            .Take(5)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.UpdatedAt,
                t.UserId,
                UserName = isAdmin && t.User != null ? t.User.Username : null
            })
            .ToListAsync();

        // 6. 기간별 완료율 변화 (최근 6개월)
        var monthlyStats = new List<object>();
        for (int i = 5; i >= 0; i--)
        {
            var monthStart = DateTime.Now.AddMonths(-i).Date;
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            
            var monthTodos = userTodos.Where(t => t.CreatedAt >= monthStart && t.CreatedAt <= monthEnd);
            var monthCompleted = monthTodos.Where(t => t.IsCompleted);
            
            monthlyStats.Add(new
            {
                Month = monthStart.ToString("yyyy-MM"),
                MonthName = monthStart.ToString("MM월"),
                Total = await monthTodos.CountAsync(),
                Completed = await monthCompleted.CountAsync(),
                CompletionRate = 0.0 // 프론트엔드에서 계산
            });
        }

        var dashboardStats = new
        {
            StatusStats = statusStats,
            PriorityStats = priorityStats,
            UpcomingTodos = upcomingTodos,
            UserStats = userStats,
            RecentTodos = recentTodos,
            RecentlyCompletedTodos = recentlyCompletedTodos,
            MonthlyStats = monthlyStats,
            IsAdmin = isAdmin
        };

        return Ok(dashboardStats);
    }
    
    /// <summary>
    /// 사용 가능한 카테고리 목록을 조회합니다
    /// </summary>
    /// <returns>카테고리 목록 (값과 한글명)</returns>
    /// <response code="200">성공적으로 카테고리 목록을 반환합니다</response>
    [HttpGet("categories")]
    public ActionResult<object> GetCategories()
    {
        var categories = Enum.GetValues<Category>()
            .Select(c => new
            {
                Value = (int)c,
                Name = GetCategoryName(c)
            })
            .ToList();
        
        return Ok(categories);
    }
    
    /// <summary>
    /// 사용 가능한 우선순위 목록을 조회합니다
    /// </summary>
    /// <returns>우선순위 목록 (값과 한글명)</returns>
    /// <response code="200">성공적으로 우선순위 목록을 반환합니다</response>
    [HttpGet("priorities")]
    public ActionResult<object> GetPriorities()
    {
        var priorities = Enum.GetValues<Priority>()
            .Select(p => new
            {
                Value = (int)p,
                Name = GetPriorityName(p)
            })
            .ToList();
        
        return Ok(priorities);
    }
    
    /// <summary>
    /// 사용 가능한 상태 목록을 조회합니다
    /// </summary>
    /// <returns>상태 목록 (값과 한글명)</returns>
    /// <response code="200">성공적으로 상태 목록을 반환합니다</response>
    [HttpGet("statuses")]
    public ActionResult<object> GetStatuses()
    {
        var statuses = Enum.GetValues<TodoStatus>()
            .Select(s => new
            {
                Value = (int)s,
                Name = GetStatusName(s)
            })
            .ToList();
        
        return Ok(statuses);
    }

    /// <summary>
    /// 예외 처리 테스트용 엔드포인트 (개발 환경에서만 사용)
    /// </summary>
    /// <param name="exceptionType">발생시킬 예외 타입</param>
    /// <returns>예외 발생</returns>
    [HttpGet("test-exception")]
    public ActionResult TestException([FromQuery] string exceptionType = "notfound")
    {
        _logger.LogInformation($"예외 테스트 요청: {exceptionType}");
        
        return exceptionType.ToLower() switch
        {
            "notfound" => throw new NotFoundException("TestResource", 999),
            "validation" => throw new ValidationException("TestField", "테스트 검증 오류입니다."),
            "business" => throw new BusinessLogicException("테스트 비즈니스 로직 오류입니다."),
            "argument" => throw new ArgumentException("테스트 인수 오류입니다."),
            "unauthorized" => throw new UnauthorizedAccessException("테스트 인증 오류입니다."),
            "notimplemented" => throw new NotImplementedException("테스트 미구현 기능입니다."),
            "timeout" => throw new TimeoutException("테스트 시간 초과입니다."),
            "general" => throw new Exception("테스트 일반 예외입니다."),
            _ => throw new ArgumentException($"알 수 없는 예외 타입: {exceptionType}")
        };
    }
    
    // 헬퍼 메서드들
    private static string GetCategoryName(Category category)
    {
        return category switch
        {
            Category.Work => "업무",
            Category.Personal => "개인",
            Category.Shopping => "쇼핑",
            Category.Health => "건강",
            Category.Education => "교육",
            Category.Other => "기타",
            _ => "알 수 없음"
        };
    }
    
    private static string GetPriorityName(Priority priority)
    {
        return priority switch
        {
            Priority.Low => "낮음",
            Priority.Medium => "보통",
            Priority.High => "높음",
            _ => "알 수 없음"
        };
    }
    
    private static string GetStatusName(TodoStatus status)
    {
        return status switch
        {
            TodoStatus.NotStarted => "시작 전",
            TodoStatus.InProgress => "진행 중",
            TodoStatus.Completed => "완료",
            TodoStatus.OnHold => "보류",
            _ => "알 수 없음"
        };
    }
}
