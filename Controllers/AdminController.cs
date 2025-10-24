using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoAPI.Data;
using TodoAPI.Models;
using TodoAPI.Services;
using System.Security.Claims;

namespace TodoAPI.Controllers;

/// <summary>
/// 관리자 전용 API 컨트롤러
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly TodoDbContext _context;
    private readonly ILogger<AdminController> _logger;

    public AdminController(TodoDbContext context, ILogger<AdminController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// 관리자 권한 확인
    /// </summary>
    private bool IsAdmin()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
        {
            return false;
        }

        var user = _context.Users.Find(userId);
        return user?.Role == UserRole.Admin;
    }

    /// <summary>
    /// 현재 사용자 ID 가져오기
    /// </summary>
    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("사용자 인증이 필요합니다.");
        }
        return userId;
    }

    /// <summary>
    /// 전체 사용자 목록 조회
    /// </summary>
    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetAllUsers()
    {
        if (!IsAdmin())
        {
            return Forbid("관리자 권한이 필요합니다.");
        }

        _logger.LogInformation($"전체 사용자 목록 조회 요청 - 관리자: {GetCurrentUserId()}");

        var users = await _context.Users
            .OrderBy(u => u.CreatedAt)
            .Select(u => new UserResponse
            {
                Id = u.Id,
                Username = u.Username,
                Email = u.Email,
                FirstName = u.FirstName,
                LastName = u.LastName,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt,
                IsActive = u.IsActive,
                Role = u.Role,
                RoleName = u.Role == UserRole.Admin ? "관리자" : "사용자"
            })
            .ToListAsync();

        return Ok(users);
    }

    /// <summary>
    /// 사용자 상세 정보 조회
    /// </summary>
    [HttpGet("users/{id}")]
    public async Task<ActionResult<UserResponse>> GetUser(int id)
    {
        if (!IsAdmin())
        {
            return Forbid("관리자 권한이 필요합니다.");
        }

        _logger.LogInformation($"사용자 상세 조회 요청 - ID: {id}, 관리자: {GetCurrentUserId()}");

        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound("사용자를 찾을 수 없습니다.");
        }

        var userResponse = new UserResponse
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            IsActive = user.IsActive,
            Role = user.Role,
            RoleName = user.Role == UserRole.Admin ? "관리자" : "사용자"
        };

        return Ok(userResponse);
    }

    /// <summary>
    /// 사용자 활성화/비활성화
    /// </summary>
    [HttpPut("users/{id}/toggle-active")]
    public async Task<ActionResult> ToggleUserActive(int id)
    {
        if (!IsAdmin())
        {
            return Forbid("관리자 권한이 필요합니다.");
        }

        _logger.LogInformation($"사용자 활성화 상태 변경 요청 - ID: {id}, 관리자: {GetCurrentUserId()}");

        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound("사용자를 찾을 수 없습니다.");
        }

        // 자기 자신은 비활성화할 수 없음
        if (user.Id == GetCurrentUserId())
        {
            return BadRequest("자기 자신은 비활성화할 수 없습니다.");
        }

        user.IsActive = !user.IsActive;
        await _context.SaveChangesAsync();

        _logger.LogInformation($"사용자 활성화 상태 변경 완료 - ID: {id}, 활성화: {user.IsActive}");

        return Ok(new { message = $"사용자가 {(user.IsActive ? "활성화" : "비활성화")}되었습니다." });
    }

    /// <summary>
    /// 사용자 역할 변경
    /// </summary>
    [HttpPut("users/{id}/role")]
    public async Task<ActionResult> ChangeUserRole(int id, [FromBody] ChangeRoleRequest request)
    {
        if (!IsAdmin())
        {
            return Forbid("관리자 권한이 필요합니다.");
        }

        _logger.LogInformation($"사용자 역할 변경 요청 - ID: {id}, 새 역할: {request.Role}, 관리자: {GetCurrentUserId()}");

        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound("사용자를 찾을 수 없습니다.");
        }

        // 자기 자신의 역할은 변경할 수 없음
        if (user.Id == GetCurrentUserId())
        {
            return BadRequest("자기 자신의 역할은 변경할 수 없습니다.");
        }

        user.Role = request.Role;
        await _context.SaveChangesAsync();

        _logger.LogInformation($"사용자 역할 변경 완료 - ID: {id}, 새 역할: {user.Role}");

        return Ok(new { message = "사용자 역할이 변경되었습니다." });
    }

    /// <summary>
    /// 전체 Todo 목록 조회 (모든 사용자)
    /// </summary>
    [HttpGet("todos")]
    public async Task<ActionResult<IEnumerable<TodoResponse>>> GetAllTodos()
    {
        if (!IsAdmin())
        {
            return Forbid("관리자 권한이 필요합니다.");
        }

        _logger.LogInformation($"전체 Todo 목록 조회 요청 - 관리자: {GetCurrentUserId()}");

        var todos = await _context.Todos
            .Include(t => t.User)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TodoResponse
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
                StartDate = t.StartDate,
                DueDate = t.DueDate,
                Tags = t.Tags,
                TagList = t.TagList,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                UserId = t.UserId,
                UserName = t.User != null ? t.User.Username : "Unknown"
            })
            .ToListAsync();

        return Ok(todos);
    }

    /// <summary>
    /// 특정 사용자의 Todo 목록 조회
    /// </summary>
    [HttpGet("users/{userId}/todos")]
    public async Task<ActionResult<IEnumerable<TodoResponse>>> GetUserTodos(int userId)
    {
        if (!IsAdmin())
        {
            return Forbid("관리자 권한이 필요합니다.");
        }

        _logger.LogInformation($"사용자 Todo 목록 조회 요청 - 사용자 ID: {userId}, 관리자: {GetCurrentUserId()}");

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return NotFound("사용자를 찾을 수 없습니다.");
        }

        var todos = await _context.Todos
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TodoResponse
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
                StartDate = t.StartDate,
                DueDate = t.DueDate,
                Tags = t.Tags,
                TagList = t.TagList,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                UserId = t.UserId,
                UserName = t.User != null ? t.User.Username : "Unknown"
            })
            .ToListAsync();

        return Ok(todos);
    }

    /// <summary>
    /// 시스템 통계 조회
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult<object>> GetSystemStats()
    {
        if (!IsAdmin())
        {
            return Forbid("관리자 권한이 필요합니다.");
        }

        _logger.LogInformation($"시스템 통계 조회 요청 - 관리자: {GetCurrentUserId()}");

        var totalUsers = await _context.Users.CountAsync();
        var activeUsers = await _context.Users.CountAsync(u => u.IsActive);
        var adminUsers = await _context.Users.CountAsync(u => u.Role == UserRole.Admin);

        var totalTodos = await _context.Todos.CountAsync();
        var completedTodos = await _context.Todos.CountAsync(t => t.IsCompleted);
        var pendingTodos = totalTodos - completedTodos;

        var statusStats = await _context.Todos
            .GroupBy(t => t.Status)
            .Select(g => new
            {
                Status = g.Key,
                StatusName = GetStatusName(g.Key),
                Count = g.Count()
            })
            .ToListAsync();

        var categoryStats = await _context.Todos
            .GroupBy(t => t.Category)
            .Select(g => new
            {
                Category = g.Key,
                CategoryName = GetCategoryName(g.Key),
                Count = g.Count()
            })
            .ToListAsync();

        var priorityStats = await _context.Todos
            .GroupBy(t => t.Priority)
            .Select(g => new
            {
                Priority = g.Key,
                PriorityName = GetPriorityName(g.Key),
                Count = g.Count()
            })
            .ToListAsync();

        var overdueTodos = await _context.Todos
            .CountAsync(t => t.DueDate.HasValue && t.DueDate < DateTime.Now && !t.IsCompleted);

        var recentUsers = await _context.Users
            .OrderByDescending(u => u.CreatedAt)
            .Take(5)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                u.CreatedAt,
                u.IsActive,
                Role = u.Role == UserRole.Admin ? "관리자" : "사용자"
            })
            .ToListAsync();

        var stats = new
        {
            Users = new
            {
                Total = totalUsers,
                Active = activeUsers,
                Inactive = totalUsers - activeUsers,
                Admins = adminUsers,
                RegularUsers = totalUsers - adminUsers
            },
            Todos = new
            {
                Total = totalTodos,
                Completed = completedTodos,
                Pending = pendingTodos,
                Overdue = overdueTodos,
                CompletionRate = totalTodos > 0 ? Math.Round((double)completedTodos / totalTodos * 100, 2) : 0
            },
            StatusStats = statusStats,
            CategoryStats = categoryStats,
            PriorityStats = priorityStats,
            RecentUsers = recentUsers
        };

        return Ok(stats);
    }

    // 헬퍼 메서드들
    private static string GetStatusName(TodoStatus status)
    {
        return status switch
        {
            TodoStatus.NotStarted => "시작 전",
            TodoStatus.InProgress => "진행 중",
            TodoStatus.Completed => "완료",
            TodoStatus.OnHold => "보류",
            _ => "시작 전"
        };
    }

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
            _ => "기타"
        };
    }

    private static string GetPriorityName(Priority priority)
    {
        return priority switch
        {
            Priority.Low => "낮음",
            Priority.Medium => "보통",
            Priority.High => "높음",
            _ => "보통"
        };
    }
}

/// <summary>
/// 역할 변경 요청 DTO
/// </summary>
public class ChangeRoleRequest
{
    public UserRole Role { get; set; }
}

/// <summary>
/// 관리자용 Todo 응답 DTO (사용자 정보 포함)
/// </summary>
public class TodoResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsCompleted { get; set; }
    public TodoStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public Category Category { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public Priority Priority { get; set; }
    public string PriorityName { get; set; } = string.Empty;
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string? Tags { get; set; }
    public string[] TagList { get; set; } = Array.Empty<string>();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
}
