using System.ComponentModel.DataAnnotations;
using TodoAPI.Models.Enums;

namespace TodoAPI.Models
{
    public class EquipmentFailure
    {
        public int Id { get; set; }
        public int EquipmentId { get; set; }

        [Required(ErrorMessage = "고장 유형은 필수입니다.")]
        public FailureType Type { get; set; }

        [Required(ErrorMessage = "고장 심각도는 필수입니다.")]
        public FailureSeverity Severity { get; set; }

        [Required(ErrorMessage = "고장 제목은 필수입니다.")]
        [StringLength(200, ErrorMessage = "고장 제목은 200자를 초과할 수 없습니다.")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "고장 설명은 1000자를 초과할 수 없습니다.")]
        public string? Description { get; set; }

        public DateTime FailureDate { get; set; } = DateTime.Now;
        public DateTime? ResolvedDate { get; set; }

        [StringLength(1000, ErrorMessage = "원인 분석은 1000자를 초과할 수 없습니다.")]
        public string? RootCause { get; set; }

        [StringLength(1000, ErrorMessage = "해결 방법은 1000자를 초과할 수 없습니다.")]
        public string? Resolution { get; set; }

        [StringLength(1000, ErrorMessage = "예방 조치는 1000자를 초과할 수 없습니다.")]
        public string? PreventiveAction { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "수리 비용은 0 이상이어야 합니다.")]
        public decimal? RepairCost { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "다운타임(분)은 0 이상이어야 합니다.")]
        public int? DowntimeMinutes { get; set; }

        [StringLength(1000, ErrorMessage = "비고는 1000자를 초과할 수 없습니다.")]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // 관계
        public int? AssignedToUserId { get; set; }
        public virtual User? AssignedToUser { get; set; }

        public int ReportedByUserId { get; set; }
        public virtual User ReportedByUser { get; set; }

        public virtual Equipment Equipment { get; set; }
    }
}
