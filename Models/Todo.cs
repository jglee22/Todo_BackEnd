using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Models;

public enum Priority
{
    Low = 1,      // 낮음
    Medium = 2,   // 보통
    High = 3      // 높음
}

public enum Category
{
    Work = 1,     // 업무
    Personal = 2, // 개인
    Shopping = 3, // 쇼핑
    Health = 4,   // 건강
    Education = 5, // 교육
    Other = 6     // 기타
}

public enum TodoStatus
{
    NotStarted = 1,  // 시작 전
    InProgress = 2,  // 진행 중
    Completed = 3,   // 완료
    OnHold = 4       // 보류
}

public class Todo
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "제목은 필수입니다.")]
    [StringLength(100, ErrorMessage = "제목은 100자를 초과할 수 없습니다.")]
    public string Title { get; set; } = string.Empty;
    
    [StringLength(500, ErrorMessage = "설명은 500자를 초과할 수 없습니다.")]
    public string? Description { get; set; }
    
    public bool IsCompleted { get; set; } = false;
    
    [Required(ErrorMessage = "상태는 필수입니다.")]
    public TodoStatus Status { get; set; } = TodoStatus.NotStarted;
    
    [Required(ErrorMessage = "카테고리는 필수입니다.")]
    public Category Category { get; set; } = Category.Other;
    
    [Required(ErrorMessage = "우선순위는 필수입니다.")]
    public Priority Priority { get; set; } = Priority.Medium;
    
    public DateTime? StartDate { get; set; } // 시작일
    
    public DateTime? DueDate { get; set; } // 마감일
    
    [StringLength(200, ErrorMessage = "태그는 200자를 초과할 수 없습니다.")]
    public string? Tags { get; set; } // 쉼표로 구분된 태그들 (예: "중요,긴급,회의")
    
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    
    public DateTime? UpdatedAt { get; set; }

    // 사용자 ID (외래 키)
    [Required(ErrorMessage = "사용자 ID는 필수입니다.")]
    public int UserId { get; set; }

    // 네비게이션 속성
    public User? User { get; set; }
    
    // 첨부파일 관계
    public virtual ICollection<TodoAttachment> Attachments { get; set; } = new List<TodoAttachment>();
    
    // 하위 작업 관계
    public virtual ICollection<SubTask> SubTasks { get; set; } = new List<SubTask>();
    
    // 태그를 배열로 반환하는 헬퍼 속성
    public string[] TagList => 
        string.IsNullOrEmpty(Tags) 
            ? Array.Empty<string>() 
            : Tags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                  .Select(tag => tag.Trim())
                  .ToArray();
}
