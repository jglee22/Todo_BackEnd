using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TodoAPI.Models;

namespace TodoAPI.Hubs
{
    [Authorize]
    public class NotificationHub : Hub<INotificationHubClient>
    {
        private readonly ILogger<NotificationHub> _logger;

        public NotificationHub(ILogger<NotificationHub> logger)
        {
            _logger = logger;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = GetUserId();
            if (userId.HasValue)
            {
                // 사용자별 그룹에 연결
                await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
                _logger.LogInformation($"사용자 {userId}가 알림 허브에 연결됨 - 연결 ID: {Context.ConnectionId}");
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = GetUserId();
            if (userId.HasValue)
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{userId}");
                _logger.LogInformation($"사용자 {userId}가 알림 허브에서 연결 해제됨 - 연결 ID: {Context.ConnectionId}");
            }

            await base.OnDisconnectedAsync(exception);
        }

        private int? GetUserId()
        {
            var userIdClaim = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            return null;
        }
    }

    public interface INotificationHubClient
    {
        Task ReceiveNotification(NotificationMessage notification);
        Task ReceiveUnreadCount(int count);
        Task TodoUpdated(TodoUpdateMessage message);
        Task TodoCreated(TodoUpdateMessage message);
        Task TodoCompleted(TodoUpdateMessage message);
    }

    public class NotificationMessage
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Message { get; set; }
        public int Type { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public int? TodoId { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class TodoUpdateMessage
    {
        public int TodoId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty; // "created", "updated", "completed"
        public DateTime Timestamp { get; set; }
    }
}
