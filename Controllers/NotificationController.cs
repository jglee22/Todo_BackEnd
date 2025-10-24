using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoAPI.Models;
using TodoAPI.Services;

namespace TodoAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;
        private readonly ILogger<NotificationController> _logger;

        public NotificationController(INotificationService notificationService, ILogger<NotificationController> logger)
        {
            _notificationService = notificationService;
            _logger = logger;
        }

        /// <summary>
        /// 사용자의 알림 목록을 조회합니다.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<PagedResult<NotificationResponse>>> GetNotifications(
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 10)
        {
            try
            {
                var userId = GetCurrentUserId();
                var notifications = await _notificationService.GetUserNotificationsAsync(userId, page, pageSize);
                var totalCount = await _notificationService.GetUnreadNotificationCountAsync(userId);

                var notificationResponses = notifications.Select(n => new NotificationResponse
                {
                    Id = n.Id,
                    Title = n.Title,
                    Message = n.Message,
                    Type = (int)n.Type,
                    TypeName = GetNotificationTypeName(n.Type),
                    Status = (int)n.Status,
                    StatusName = GetNotificationStatusName(n.Status),
                    TodoId = n.TodoId,
                    CreatedAt = n.CreatedAt,
                    ReadAt = n.ReadAt
                }).ToList();

                var result = new PagedResult<NotificationResponse>
                {
                    Items = notificationResponses,
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize,
                    TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "알림 목록 조회 실패");
                return StatusCode(500, "알림 목록을 조회하는 중 오류가 발생했습니다.");
            }
        }

        /// <summary>
        /// 읽지 않은 알림 개수를 조회합니다.
        /// </summary>
        [HttpGet("unread-count")]
        public async Task<ActionResult<int>> GetUnreadCount()
        {
            try
            {
                var userId = GetCurrentUserId();
                var count = await _notificationService.GetUnreadNotificationCountAsync(userId);
                return Ok(count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "읽지 않은 알림 개수 조회 실패");
                return StatusCode(500, "읽지 않은 알림 개수를 조회하는 중 오류가 발생했습니다.");
            }
        }

        /// <summary>
        /// 특정 알림을 읽음 처리합니다.
        /// </summary>
        [HttpPatch("{id}/read")]
        public async Task<ActionResult> MarkAsRead(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _notificationService.MarkAsReadAsync(id, userId);
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"알림 읽음 처리 실패 - 알림 ID: {id}");
                return StatusCode(500, "알림을 읽음 처리하는 중 오류가 발생했습니다.");
            }
        }

        /// <summary>
        /// 모든 알림을 읽음 처리합니다.
        /// </summary>
        [HttpPatch("mark-all-read")]
        public async Task<ActionResult> MarkAllAsRead()
        {
            try
            {
                var userId = GetCurrentUserId();
                await _notificationService.MarkAllAsReadAsync(userId);
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "모든 알림 읽음 처리 실패");
                return StatusCode(500, "모든 알림을 읽음 처리하는 중 오류가 발생했습니다.");
            }
        }

        /// <summary>
        /// 특정 알림을 삭제합니다.
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteNotification(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _notificationService.DeleteNotificationAsync(id, userId);
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"알림 삭제 실패 - 알림 ID: {id}");
                return StatusCode(500, "알림을 삭제하는 중 오류가 발생했습니다.");
            }
        }

        /// <summary>
        /// 마감일 알림을 확인합니다. (관리자용)
        /// </summary>
        [HttpPost("check-due-date-reminders")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> CheckDueDateReminders()
        {
            try
            {
                await _notificationService.CheckDueDateRemindersAsync();
                return Ok("마감일 알림 확인이 완료되었습니다.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "마감일 알림 확인 실패");
                return StatusCode(500, "마감일 알림을 확인하는 중 오류가 발생했습니다.");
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

        private string GetNotificationTypeName(NotificationType type)
        {
            return type switch
            {
                NotificationType.DueDateReminder => "마감일 알림",
                NotificationType.TodoCreated => "Todo 생성",
                NotificationType.TodoUpdated => "Todo 수정",
                NotificationType.TodoCompleted => "Todo 완료",
                NotificationType.SystemMessage => "시스템 메시지",
                _ => "알 수 없음"
            };
        }

        private string GetNotificationStatusName(NotificationStatus status)
        {
            return status switch
            {
                NotificationStatus.Unread => "읽지 않음",
                NotificationStatus.Read => "읽음",
                NotificationStatus.Archived => "보관됨",
                _ => "알 수 없음"
            };
        }
    }

    public class NotificationResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Message { get; set; }
        public int Type { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public int? TodoId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }
}
