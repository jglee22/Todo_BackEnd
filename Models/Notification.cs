using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Models
{
    public class Notification
    {
        public int Id { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(1000)]
        public string? Message { get; set; }
        
        [Required]
        public NotificationType Type { get; set; }
        
        [Required]
        public NotificationStatus Status { get; set; }
        
        public int? TodoId { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        public DateTime? ReadAt { get; set; }
        
        // Navigation properties
        public User User { get; set; } = null!;
        public Todo? Todo { get; set; }
    }
    
    public enum NotificationType
    {
        DueDateReminder = 1,    // 마감일 알림
        TodoCreated = 2,        // Todo 생성 알림
        TodoUpdated = 3,        // Todo 수정 알림
        TodoCompleted = 4,       // Todo 완료 알림
        SystemMessage = 5        // 시스템 메시지
    }
    
    public enum NotificationStatus
    {
        Unread = 1,     // 읽지 않음
        Read = 2,       // 읽음
        Archived = 3    // 보관됨
    }
}
