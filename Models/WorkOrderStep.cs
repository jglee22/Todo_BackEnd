using System.ComponentModel.DataAnnotations;
using TodoAPI.Models.Enums;

namespace TodoAPI.Models
{
    public class WorkOrderStep
    {
        public int Id { get; set; }
        
        public int WorkOrderId { get; set; }
        
        [Required(ErrorMessage = "작업 단계명은 필수입니다.")]
        [StringLength(200, ErrorMessage = "작업 단계명은 200자를 초과할 수 없습니다.")]
        public string StepName { get; set; } = string.Empty;
        
        [StringLength(500, ErrorMessage = "작업 설명은 500자를 초과할 수 없습니다.")]
        public string? Description { get; set; }
        
        public int Sequence { get; set; } // 작업 순서
        
        public int EstimatedMinutes { get; set; } = 0; // 예상 소요 시간 (분)
        
        public int ActualMinutes { get; set; } = 0; // 실제 소요 시간 (분)
        
        public WorkOrderStepStatus Status { get; set; } = WorkOrderStepStatus.Pending;
        
        public DateTime? StartedAt { get; set; }
        
        public DateTime? CompletedAt { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        public int AssignedToUserId { get; set; }
        
        // 관계 설정
        public virtual WorkOrder WorkOrder { get; set; } = null!;
        public virtual User AssignedToUser { get; set; } = null!;
        
        // 계산 속성
        public bool IsCompleted => Status == WorkOrderStepStatus.Completed;
        public bool IsInProgress => Status == WorkOrderStepStatus.InProgress;
        public TimeSpan? Duration => StartedAt.HasValue && CompletedAt.HasValue ? CompletedAt.Value - StartedAt.Value : null;
    }
}
