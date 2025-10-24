using System.ComponentModel.DataAnnotations;
using TodoAPI.Models.Enums;

namespace TodoAPI.Models
{
    public class WorkOrder
    {
        public int Id { get; set; }
        
        [Required(ErrorMessage = "작업 지시서 번호는 필수입니다.")]
        [StringLength(50, ErrorMessage = "작업 지시서 번호는 50자를 초과할 수 없습니다.")]
        public string OrderNumber { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "제품명은 필수입니다.")]
        [StringLength(200, ErrorMessage = "제품명은 200자를 초과할 수 없습니다.")]
        public string ProductName { get; set; } = string.Empty;
        
        [StringLength(500, ErrorMessage = "제품 설명은 500자를 초과할 수 없습니다.")]
        public string? Description { get; set; }
        
        public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Pending;
        
        public WorkOrderPriority Priority { get; set; } = WorkOrderPriority.Medium;
        
        public int PlannedQuantity { get; set; } = 0;
        
        public int CompletedQuantity { get; set; } = 0;
        
        public int DefectiveQuantity { get; set; } = 0;
        
        public DateTime? StartDate { get; set; }
        
        public DateTime? DueDate { get; set; }
        
        public DateTime? CompletedDate { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
        
        public int AssignedToUserId { get; set; }
        
        public int CreatedByUserId { get; set; }
        
        // 관계 설정
        public virtual User AssignedToUser { get; set; } = null!;
        public virtual User CreatedByUser { get; set; } = null!;
        public virtual ICollection<WorkOrderStep> Steps { get; set; } = new List<WorkOrderStep>();
        public virtual ICollection<QualityCheck> QualityChecks { get; set; } = new List<QualityCheck>();
        public virtual ICollection<WorkOrderAttachment> Attachments { get; set; } = new List<WorkOrderAttachment>();
        
        // 계산 속성
        public double ProgressPercentage => PlannedQuantity > 0 ? (double)CompletedQuantity / PlannedQuantity * 100 : 0;
        public int RemainingQuantity => PlannedQuantity - CompletedQuantity;
        public bool IsCompleted => Status == WorkOrderStatus.Completed;
        public bool IsOverdue => DueDate.HasValue && DueDate.Value < DateTime.Now && !IsCompleted;
    }
}
