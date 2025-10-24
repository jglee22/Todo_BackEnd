using System.ComponentModel.DataAnnotations;
using TodoAPI.Models.Enums;

namespace TodoAPI.Models
{
    public class MaintenanceRecord
    {
        public int Id { get; set; }
        public int EquipmentId { get; set; }

        [Required(ErrorMessage = "정비 유형은 필수입니다.")]
        public MaintenanceType Type { get; set; }

        [Required(ErrorMessage = "정비 상태는 필수입니다.")]
        public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Scheduled;

        [Required(ErrorMessage = "정비 제목은 필수입니다.")]
        [StringLength(200, ErrorMessage = "정비 제목은 200자를 초과할 수 없습니다.")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "설명은 1000자를 초과할 수 없습니다.")]
        public string? Description { get; set; }

        public DateTime? ScheduledDate { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? CompletedDate { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "예상 소요 시간(분)은 0 이상이어야 합니다.")]
        public int? EstimatedDurationMinutes { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "실제 소요 시간(분)은 0 이상이어야 합니다.")]
        public int? ActualDurationMinutes { get; set; }

        [StringLength(500, ErrorMessage = "사용된 부품은 500자를 초과할 수 없습니다.")]
        public string? PartsUsed { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "비용은 0 이상이어야 합니다.")]
        public decimal? Cost { get; set; }

        [StringLength(1000, ErrorMessage = "작업 내용은 1000자를 초과할 수 없습니다.")]
        public string? WorkPerformed { get; set; }

        [StringLength(1000, ErrorMessage = "비고는 1000자를 초과할 수 없습니다.")]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // 관계
        public int? AssignedToUserId { get; set; }
        public virtual User? AssignedToUser { get; set; }

        public int CreatedByUserId { get; set; }
        public virtual User CreatedByUser { get; set; }

        public virtual Equipment Equipment { get; set; }
    }
}
