using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Models
{
    public class WorkOrderAttachment
    {
        public int Id { get; set; }
        
        public int WorkOrderId { get; set; }
        
        [Required(ErrorMessage = "파일명은 필수입니다.")]
        [StringLength(255, ErrorMessage = "파일명은 255자를 초과할 수 없습니다.")]
        public string FileName { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "파일 경로는 필수입니다.")]
        [StringLength(500, ErrorMessage = "파일 경로는 500자를 초과할 수 없습니다.")]
        public string FilePath { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "파일 타입은 필수입니다.")]
        [StringLength(100, ErrorMessage = "파일 타입은 100자를 초과할 수 없습니다.")]
        public string ContentType { get; set; } = string.Empty;
        
        public long FileSize { get; set; }
        
        public DateTime UploadedAt { get; set; } = DateTime.Now;
        
        public int UploadedBy { get; set; }
        
        // 관계 설정
        public virtual WorkOrder WorkOrder { get; set; } = null!;
        public virtual User User { get; set; } = null!;
    }
}
