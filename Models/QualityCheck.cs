using System.ComponentModel.DataAnnotations;
using TodoAPI.Models.Enums;

namespace TodoAPI.Models
{
    public class QualityCheck
    {
        public int Id { get; set; }
        
        public int WorkOrderId { get; set; }
        
        [Required(ErrorMessage = "검사 항목은 필수입니다.")]
        [StringLength(200, ErrorMessage = "검사 항목은 200자를 초과할 수 없습니다.")]
        public string CheckItem { get; set; } = string.Empty;
        
        [StringLength(500, ErrorMessage = "검사 기준은 500자를 초과할 수 없습니다.")]
        public string? Standard { get; set; }
        
        public QualityCheckType Type { get; set; } = QualityCheckType.Inspection;
        
        public QualityCheckResult Result { get; set; } = QualityCheckResult.Pending;
        
        public string? MeasuredValue { get; set; } // 측정값
        
        public string? Notes { get; set; } // 비고
        
        public DateTime CheckedAt { get; set; } = DateTime.Now;
        
        public int CheckedByUserId { get; set; }
        
        // 관계 설정
        public virtual WorkOrder WorkOrder { get; set; } = null!;
        public virtual User CheckedByUser { get; set; } = null!;
        
        // 계산 속성
        public bool IsPassed => Result == QualityCheckResult.Passed;
        public bool IsFailed => Result == QualityCheckResult.Failed;
        public bool IsPending => Result == QualityCheckResult.Pending;
    }
}
