using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Models
{
    public class SubTask
    {
        public int Id { get; set; }
        
        [Required]
        public int TodoId { get; set; }
        
        [Required]
        [MaxLength(500)]
        public string Title { get; set; } = string.Empty;
        
        public bool IsCompleted { get; set; } = false;
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        public DateTime? CompletedAt { get; set; }
        
        public int Order { get; set; } = 0; // 정렬 순서
        
        // Navigation properties
        public virtual Todo Todo { get; set; } = null!;
    }
}
