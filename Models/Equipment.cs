using System.ComponentModel.DataAnnotations;
using TodoAPI.Models.Enums;

namespace TodoAPI.Models
{
    public class Equipment
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "설비 코드는 필수입니다.")]
        [StringLength(50, ErrorMessage = "설비 코드는 50자를 초과할 수 없습니다.")]
        public string EquipmentCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "설비명은 필수입니다.")]
        [StringLength(200, ErrorMessage = "설비명은 200자를 초과할 수 없습니다.")]
        public string EquipmentName { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "설명은 500자를 초과할 수 없습니다.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "설비 타입은 필수입니다.")]
        public EquipmentType Type { get; set; }

        [Required(ErrorMessage = "설비 상태는 필수입니다.")]
        public EquipmentStatus Status { get; set; } = EquipmentStatus.Operational;

        [StringLength(100, ErrorMessage = "제조사는 100자를 초과할 수 없습니다.")]
        public string? Manufacturer { get; set; }

        [StringLength(100, ErrorMessage = "모델명은 100자를 초과할 수 없습니다.")]
        public string? Model { get; set; }

        [StringLength(50, ErrorMessage = "시리얼 번호는 50자를 초과할 수 없습니다.")]
        public string? SerialNumber { get; set; }

        public DateTime? InstallationDate { get; set; }
        public DateTime? LastMaintenanceDate { get; set; }
        public DateTime? NextMaintenanceDate { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "예상 수명(시간)은 0 이상이어야 합니다.")]
        public int? ExpectedLifetimeHours { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "현재 가동 시간은 0 이상이어야 합니다.")]
        public int CurrentOperatingHours { get; set; } = 0;

        [StringLength(200, ErrorMessage = "위치는 200자를 초과할 수 없습니다.")]
        public string? Location { get; set; }

        [StringLength(100, ErrorMessage = "담당 부서는 100자를 초과할 수 없습니다.")]
        public string? Department { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // 관계
        public int? AssignedToUserId { get; set; }
        public virtual User? AssignedToUser { get; set; }

        public int CreatedByUserId { get; set; }
        public virtual User CreatedByUser { get; set; }

        public virtual ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
        public virtual ICollection<EquipmentFailure> Failures { get; set; } = new List<EquipmentFailure>();
        public virtual ICollection<EquipmentAttachment> Attachments { get; set; } = new List<EquipmentAttachment>();
    }
}
