using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Models
{
    public class EquipmentAttachment
    {
        public int Id { get; set; }
        public int EquipmentId { get; set; }

        [Required(ErrorMessage = "파일 이름은 필수입니다.")]
        [StringLength(255, ErrorMessage = "파일 이름은 255자를 초과할 수 없습니다.")]
        public string FileName { get; set; } = string.Empty;

        [Required(ErrorMessage = "파일 경로는 필수입니다.")]
        [StringLength(500, ErrorMessage = "파일 경로는 500자를 초과할 수 없습니다.")]
        public string FilePath { get; set; } = string.Empty;

        [Required(ErrorMessage = "콘텐츠 타입은 필수입니다.")]
        [StringLength(100, ErrorMessage = "콘텐츠 타입은 100자를 초과할 수 없습니다.")]
        public string ContentType { get; set; } = string.Empty;

        [Required(ErrorMessage = "파일 크기는 필수입니다.")]
        public long FileSize { get; set; }

        [StringLength(200, ErrorMessage = "파일 설명은 200자를 초과할 수 없습니다.")]
        public string? Description { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.Now;

        // 관계
        public int UploadedBy { get; set; }
        public virtual User User { get; set; }
        public virtual Equipment Equipment { get; set; }
    }
}
