using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoAPI.Data;
using TodoAPI.Models;

namespace TodoAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class SubTaskController : ControllerBase
    {
        private readonly TodoDbContext _context;
        private readonly ILogger<SubTaskController> _logger;

        public SubTaskController(TodoDbContext context, ILogger<SubTaskController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // 하위 작업 목록 조회
        [HttpGet("{todoId}")]
        public async Task<IActionResult> GetSubTasks(int todoId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Todo 존재 확인 및 권한 체크
                var todo = await _context.Todos
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.Id == todoId);

                if (todo == null)
                {
                    return NotFound("Todo를 찾을 수 없습니다.");
                }

                // 권한 체크 (본인 Todo이거나 관리자)
                if (todo.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid("하위 작업을 조회할 권한이 없습니다.");
                }

                var subTasks = await _context.SubTasks
                    .Where(s => s.TodoId == todoId)
                    .OrderBy(s => s.Order)
                    .ThenBy(s => s.CreatedAt)
                    .Select(s => new
                    {
                        id = s.Id,
                        title = s.Title,
                        isCompleted = s.IsCompleted,
                        createdAt = s.CreatedAt,
                        completedAt = s.CompletedAt,
                        order = s.Order
                    })
                    .ToListAsync();

                return Ok(subTasks);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"하위 작업 목록 조회 실패: Todo ID {todoId}");
                return StatusCode(500, "하위 작업 목록 조회 중 오류가 발생했습니다.");
            }
        }

        // 하위 작업 추가
        [HttpPost("{todoId}")]
        public async Task<IActionResult> CreateSubTask(int todoId, [FromBody] CreateSubTaskRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Todo 존재 확인 및 권한 체크
                var todo = await _context.Todos
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.Id == todoId);

                if (todo == null)
                {
                    return NotFound("Todo를 찾을 수 없습니다.");
                }

                // 권한 체크 (본인 Todo이거나 관리자)
                if (todo.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid("하위 작업을 추가할 권한이 없습니다.");
                }

                if (string.IsNullOrWhiteSpace(request.Title))
                {
                    return BadRequest("하위 작업 제목은 필수입니다.");
                }

                // 다음 순서 번호 계산
                var maxOrder = await _context.SubTasks
                    .Where(s => s.TodoId == todoId)
                    .MaxAsync(s => (int?)s.Order) ?? 0;

                var subTask = new SubTask
                {
                    TodoId = todoId,
                    Title = request.Title.Trim(),
                    Order = maxOrder + 1,
                    CreatedAt = DateTime.Now
                };

                _context.SubTasks.Add(subTask);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"하위 작업 추가 완료: {subTask.Title}, Todo ID: {todoId}, 사용자 ID: {currentUserId}");

                return Ok(new
                {
                    id = subTask.Id,
                    title = subTask.Title,
                    isCompleted = subTask.IsCompleted,
                    createdAt = subTask.CreatedAt,
                    completedAt = subTask.CompletedAt,
                    order = subTask.Order,
                    message = "하위 작업이 성공적으로 추가되었습니다."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"하위 작업 추가 실패: Todo ID {todoId}");
                return StatusCode(500, "하위 작업 추가 중 오류가 발생했습니다.");
            }
        }

        // 하위 작업 완료/미완료 토글
        [HttpPut("{subTaskId}/toggle")]
        public async Task<IActionResult> ToggleSubTask(int subTaskId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                var subTask = await _context.SubTasks
                    .Include(s => s.Todo)
                    .ThenInclude(t => t.User)
                    .FirstOrDefaultAsync(s => s.Id == subTaskId);

                if (subTask == null)
                {
                    return NotFound("하위 작업을 찾을 수 없습니다.");
                }

                // 권한 체크 (본인 Todo이거나 관리자)
                if (subTask.Todo.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid("하위 작업을 수정할 권한이 없습니다.");
                }

                subTask.IsCompleted = !subTask.IsCompleted;
                subTask.CompletedAt = subTask.IsCompleted ? DateTime.Now : null;

                await _context.SaveChangesAsync();

                // 자동 완료 체크: 모든 하위 작업이 완료되면 Todo도 완료 처리
                await CheckAndCompleteTodoIfAllSubTasksDone(subTask.TodoId);

                _logger.LogInformation($"하위 작업 상태 변경: {subTask.Title}, 완료: {subTask.IsCompleted}, 사용자 ID: {currentUserId}");

                return Ok(new
                {
                    id = subTask.Id,
                    title = subTask.Title,
                    isCompleted = subTask.IsCompleted,
                    completedAt = subTask.CompletedAt,
                    message = subTask.IsCompleted ? "하위 작업이 완료되었습니다." : "하위 작업이 미완료로 변경되었습니다."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"하위 작업 상태 변경 실패: SubTask ID {subTaskId}");
                return StatusCode(500, "하위 작업 상태 변경 중 오류가 발생했습니다.");
            }
        }

        // 하위 작업 수정
        [HttpPut("{subTaskId}")]
        public async Task<IActionResult> UpdateSubTask(int subTaskId, [FromBody] UpdateSubTaskRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                var subTask = await _context.SubTasks
                    .Include(s => s.Todo)
                    .ThenInclude(t => t.User)
                    .FirstOrDefaultAsync(s => s.Id == subTaskId);

                if (subTask == null)
                {
                    return NotFound("하위 작업을 찾을 수 없습니다.");
                }

                // 권한 체크 (본인 Todo이거나 관리자)
                if (subTask.Todo.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid("하위 작업을 수정할 권한이 없습니다.");
                }

                if (string.IsNullOrWhiteSpace(request.Title))
                {
                    return BadRequest("하위 작업 제목은 필수입니다.");
                }

                subTask.Title = request.Title.Trim();
                await _context.SaveChangesAsync();

                _logger.LogInformation($"하위 작업 수정 완료: {subTask.Title}, SubTask ID: {subTaskId}, 사용자 ID: {currentUserId}");

                return Ok(new
                {
                    id = subTask.Id,
                    title = subTask.Title,
                    isCompleted = subTask.IsCompleted,
                    completedAt = subTask.CompletedAt,
                    message = "하위 작업이 성공적으로 수정되었습니다."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"하위 작업 수정 실패: SubTask ID {subTaskId}");
                return StatusCode(500, "하위 작업 수정 중 오류가 발생했습니다.");
            }
        }

        // 하위 작업 삭제
        [HttpDelete("{subTaskId}")]
        public async Task<IActionResult> DeleteSubTask(int subTaskId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                var subTask = await _context.SubTasks
                    .Include(s => s.Todo)
                    .ThenInclude(t => t.User)
                    .FirstOrDefaultAsync(s => s.Id == subTaskId);

                if (subTask == null)
                {
                    return NotFound("하위 작업을 찾을 수 없습니다.");
                }

                // 권한 체크 (본인 Todo이거나 관리자)
                if (subTask.Todo.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid("하위 작업을 삭제할 권한이 없습니다.");
                }

                _context.SubTasks.Remove(subTask);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"하위 작업 삭제 완료: {subTask.Title}, SubTask ID: {subTaskId}, 사용자 ID: {currentUserId}");

                return Ok(new { message = "하위 작업이 성공적으로 삭제되었습니다." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"하위 작업 삭제 실패: SubTask ID {subTaskId}");
                return StatusCode(500, "하위 작업 삭제 중 오류가 발생했습니다.");
            }
        }

        // 모든 하위 작업이 완료되면 Todo 자동 완료 처리
        private async Task CheckAndCompleteTodoIfAllSubTasksDone(int todoId)
        {
            try
            {
                var todo = await _context.Todos.FindAsync(todoId);
                if (todo == null) return;

                // 해당 Todo의 모든 하위 작업 조회
                var subTasks = await _context.SubTasks
                    .Where(s => s.TodoId == todoId)
                    .ToListAsync();

                // 하위 작업이 없으면 자동 완료하지 않음
                if (!subTasks.Any()) return;

                // 모든 하위 작업이 완료되었는지 확인
                var allSubTasksCompleted = subTasks.All(s => s.IsCompleted);

                if (allSubTasksCompleted && !todo.IsCompleted)
                {
                    // Todo 완료 처리
                    todo.IsCompleted = true;
                    todo.Status = Models.TodoStatus.Completed;
                    todo.UpdatedAt = DateTime.Now;

                    await _context.SaveChangesAsync();

                    _logger.LogInformation($"모든 하위 작업 완료로 인한 Todo 자동 완료: Todo ID {todoId}, 제목: {todo.Title}");
                }
                else if (!allSubTasksCompleted && todo.IsCompleted)
                {
                    // 일부 하위 작업이 미완료로 변경된 경우 Todo도 미완료로 변경
                    todo.IsCompleted = false;
                    todo.Status = Models.TodoStatus.InProgress; // 진행 중으로 변경
                    todo.UpdatedAt = DateTime.Now;

                    await _context.SaveChangesAsync();

                    _logger.LogInformation($"하위 작업 미완료로 인한 Todo 상태 변경: Todo ID {todoId}, 제목: {todo.Title}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Todo 자동 완료 체크 실패: Todo ID {todoId}");
            }
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            throw new UnauthorizedAccessException("사용자 ID를 찾을 수 없습니다.");
        }
    }

    // 요청 모델들
    public class CreateSubTaskRequest
    {
        public string Title { get; set; } = string.Empty;
    }

    public class UpdateSubTaskRequest
    {
        public string Title { get; set; } = string.Empty;
    }
}
