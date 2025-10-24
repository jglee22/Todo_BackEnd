using Microsoft.EntityFrameworkCore;
using TodoAPI.Data;
using TodoAPI.Models;

namespace TodoAPI.Services
{
    public interface INotificationService
    {
        Task CreateNotificationAsync(int userId, string title, string? message, NotificationType type, int? todoId = null);
        Task<List<Notification>> GetUserNotificationsAsync(int userId, int page = 1, int pageSize = 10);
        Task<int> GetUnreadNotificationCountAsync(int userId);
        Task MarkAsReadAsync(int notificationId, int userId);
        Task MarkAllAsReadAsync(int userId);
        Task DeleteNotificationAsync(int notificationId, int userId);
        Task CheckDueDateRemindersAsync();
        Task SendTodoCreatedNotificationAsync(int todoId, int userId);
        Task SendTodoUpdatedNotificationAsync(int todoId, int userId);
        Task SendTodoCompletedNotificationAsync(int todoId, int userId);
    }

    public class NotificationService : INotificationService
    {
        private readonly TodoDbContext _context;
        private readonly ILogger<NotificationService> _logger;
        private readonly IEmailService _emailService;

        public NotificationService(TodoDbContext context, ILogger<NotificationService> logger, IEmailService emailService)
        {
            _context = context;
            _logger = logger;
            _emailService = emailService;
        }

        public async Task CreateNotificationAsync(int userId, string title, string? message, NotificationType type, int? todoId = null)
        {
            try
            {
                var notification = new Notification
                {
                    UserId = userId,
                    Title = title,
                    Message = message,
                    Type = type,
                    Status = NotificationStatus.Unread,
                    TodoId = todoId,
                    CreatedAt = DateTime.Now
                };

                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"알림 생성됨 - 사용자: {userId}, 제목: {title}, 타입: {type}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"알림 생성 실패 - 사용자: {userId}, 제목: {title}");
                throw;
            }
        }

        public async Task<List<Notification>> GetUserNotificationsAsync(int userId, int page = 1, int pageSize = 10)
        {
            try
            {
                var notifications = await _context.Notifications
                    .Where(n => n.UserId == userId)
                    .OrderByDescending(n => n.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Include(n => n.Todo)
                    .ToListAsync();

                return notifications;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"사용자 알림 조회 실패 - 사용자: {userId}");
                throw;
            }
        }

        public async Task<int> GetUnreadNotificationCountAsync(int userId)
        {
            try
            {
                return await _context.Notifications
                    .CountAsync(n => n.UserId == userId && n.Status == NotificationStatus.Unread);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"읽지 않은 알림 개수 조회 실패 - 사용자: {userId}");
                throw;
            }
        }

        public async Task MarkAsReadAsync(int notificationId, int userId)
        {
            try
            {
                var notification = await _context.Notifications
                    .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);

                if (notification != null && notification.Status == NotificationStatus.Unread)
                {
                    notification.Status = NotificationStatus.Read;
                    notification.ReadAt = DateTime.Now;
                    await _context.SaveChangesAsync();

                    _logger.LogInformation($"알림 읽음 처리됨 - 알림 ID: {notificationId}, 사용자: {userId}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"알림 읽음 처리 실패 - 알림 ID: {notificationId}, 사용자: {userId}");
                throw;
            }
        }

        public async Task MarkAllAsReadAsync(int userId)
        {
            try
            {
                var unreadNotifications = await _context.Notifications
                    .Where(n => n.UserId == userId && n.Status == NotificationStatus.Unread)
                    .ToListAsync();

                foreach (var notification in unreadNotifications)
                {
                    notification.Status = NotificationStatus.Read;
                    notification.ReadAt = DateTime.Now;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation($"모든 알림 읽음 처리됨 - 사용자: {userId}, 개수: {unreadNotifications.Count}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"모든 알림 읽음 처리 실패 - 사용자: {userId}");
                throw;
            }
        }

        public async Task DeleteNotificationAsync(int notificationId, int userId)
        {
            try
            {
                var notification = await _context.Notifications
                    .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);

                if (notification != null)
                {
                    _context.Notifications.Remove(notification);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation($"알림 삭제됨 - 알림 ID: {notificationId}, 사용자: {userId}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"알림 삭제 실패 - 알림 ID: {notificationId}, 사용자: {userId}");
                throw;
            }
        }

        public async Task CheckDueDateRemindersAsync()
        {
            try
            {
                var tomorrow = DateTime.Now.AddDays(1).Date;
                var today = DateTime.Now.Date;

                // 내일 마감인 미완료 Todo들 찾기
                var dueTomorrowTodos = await _context.Todos
                    .Where(t => t.DueDate.HasValue && 
                               t.DueDate.Value.Date == tomorrow && 
                               !t.IsCompleted)
                    .Include(t => t.User)
                    .ToListAsync();

                foreach (var todo in dueTomorrowTodos)
                {
                    // 이미 오늘 마감일 알림을 보냈는지 확인
                    var existingNotification = await _context.Notifications
                        .AnyAsync(n => n.UserId == todo.UserId && 
                                     n.TodoId == todo.Id && 
                                     n.Type == NotificationType.DueDateReminder &&
                                     n.CreatedAt.Date == today);

                    if (!existingNotification)
                    {
                        await CreateNotificationAsync(
                            todo.UserId,
                            $"▲ [{todo.Title}] 마감일이 1일 남았습니다",
                            $"마감일: {todo.DueDate.Value:yyyy-MM-dd}",
                            NotificationType.DueDateReminder,
                            todo.Id
                        );

                        // 이메일 알림 발송
                        try
                        {
                            if (todo.User != null && !string.IsNullOrEmpty(todo.User.Email))
                            {
                                await _emailService.SendDueDateReminderEmailAsync(
                                    todo.User.Email,
                                    todo.User.Username,
                                    todo.Title,
                                    todo.DueDate.Value
                                );
                            }
                        }
                        catch (Exception emailEx)
                        {
                            _logger.LogError(emailEx, $"마감일 이메일 발송 실패 - Todo ID: {todo.Id}, 사용자: {todo.UserId}");
                        }
                    }
                }

                _logger.LogInformation($"마감일 알림 확인 완료 - 내일 마감 Todo: {dueTomorrowTodos.Count}개");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "마감일 알림 확인 실패");
                throw;
            }
        }

        public async Task SendTodoCreatedNotificationAsync(int todoId, int userId)
        {
            try
            {
                var todo = await _context.Todos.FindAsync(todoId);
                if (todo != null)
                {
                    await CreateNotificationAsync(
                        userId,
                        $"새로운 Todo가 생성되었습니다: {todo.Title}",
                        todo.Description,
                        NotificationType.TodoCreated,
                        todoId
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Todo 생성 알림 전송 실패 - Todo ID: {todoId}");
                throw;
            }
        }

        public async Task SendTodoUpdatedNotificationAsync(int todoId, int userId)
        {
            try
            {
                var todo = await _context.Todos.FindAsync(todoId);
                if (todo != null)
                {
                    await CreateNotificationAsync(
                        userId,
                        $"Todo가 수정되었습니다: {todo.Title}",
                        todo.Description,
                        NotificationType.TodoUpdated,
                        todoId
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Todo 수정 알림 전송 실패 - Todo ID: {todoId}");
                throw;
            }
        }

        public async Task SendTodoCompletedNotificationAsync(int todoId, int userId)
        {
            try
            {
                var todo = await _context.Todos
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.Id == todoId);
                    
                if (todo != null)
                {
                    await CreateNotificationAsync(
                        userId,
                        $"Todo가 완료되었습니다: {todo.Title}",
                        "축하합니다! Todo를 성공적으로 완료했습니다.",
                        NotificationType.TodoCompleted,
                        todoId
                    );

                    // 이메일 알림 발송
                    try
                    {
                        if (todo.User != null && !string.IsNullOrEmpty(todo.User.Email))
                        {
                            await _emailService.SendTodoCompletedEmailAsync(
                                todo.User.Email,
                                todo.User.Username,
                                todo.Title
                            );
                        }
                    }
                    catch (Exception emailEx)
                    {
                        _logger.LogError(emailEx, $"Todo 완료 이메일 발송 실패 - Todo ID: {todoId}, 사용자: {userId}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Todo 완료 알림 전송 실패 - Todo ID: {todoId}");
                throw;
            }
        }
    }
}
