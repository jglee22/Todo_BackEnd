using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Models;

/// <summary>
/// 할 일 생성 요청 데이터 전송 객체
/// </summary>
public class CreateTodoRequest
{
    [Required(ErrorMessage = "제목은 필수입니다.")]
    [StringLength(100, ErrorMessage = "제목은 100자를 초과할 수 없습니다.")]
    public string Title { get; set; } = string.Empty;
    
    [StringLength(500, ErrorMessage = "설명은 500자를 초과할 수 없습니다.")]
    public string? Description { get; set; }
    
    [Required(ErrorMessage = "상태는 필수입니다.")]
    public TodoStatus Status { get; set; } = TodoStatus.NotStarted;
    
    [Required(ErrorMessage = "카테고리는 필수입니다.")]
    public Category Category { get; set; } = Category.Other;
    
    [Required(ErrorMessage = "우선순위는 필수입니다.")]
    public Priority Priority { get; set; } = Priority.Medium;
    
    public DateTime? StartDate { get; set; } // 시작일
    
    public DateTime? DueDate { get; set; } // 마감일
    
    [StringLength(200, ErrorMessage = "태그는 200자를 초과할 수 없습니다.")]
    public string? Tags { get; set; }
}

// Todo 수정 요청 DTO
public class UpdateTodoRequest
{
    [Required(ErrorMessage = "제목은 필수입니다.")]
    [StringLength(100, ErrorMessage = "제목은 100자를 초과할 수 없습니다.")]
    public string Title { get; set; } = string.Empty;
    
    [StringLength(500, ErrorMessage = "설명은 500자를 초과할 수 없습니다.")]
    public string? Description { get; set; }
    
    public bool IsCompleted { get; set; }
    
    [Required(ErrorMessage = "상태는 필수입니다.")]
    public TodoStatus Status { get; set; }
    
    [Required(ErrorMessage = "카테고리는 필수입니다.")]
    public Category Category { get; set; }
    
    [Required(ErrorMessage = "우선순위는 필수입니다.")]
    public Priority Priority { get; set; }
    
    public DateTime? StartDate { get; set; } // 시작일
    
    public DateTime? DueDate { get; set; } // 마감일
    
    [StringLength(200, ErrorMessage = "태그는 200자를 초과할 수 없습니다.")]
    public string? Tags { get; set; }
}

// Todo 응답 DTO
public class TodoResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsCompleted { get; set; }
    public TodoStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public Category Category { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public Priority Priority { get; set; }
    public string PriorityName { get; set; } = string.Empty;
    public DateTime? StartDate { get; set; } // 시작일
    public DateTime? DueDate { get; set; } // 마감일
    public string? Tags { get; set; }
    public string[] TagList { get; set; } = Array.Empty<string>();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int UserId { get; set; }
    public string? UserName { get; set; }
}

// Todo 필터링 요청 DTO
public class TodoFilterRequest
{
    public Category? Category { get; set; }
    public Priority? Priority { get; set; }
    public bool? IsCompleted { get; set; }
    public TodoStatus? Status { get; set; }
    public DateTime? StartDateFrom { get; set; } // 시작일 범위
    public DateTime? StartDateTo { get; set; }
    public DateTime? DueDateFrom { get; set; } // 마감일 범위
    public DateTime? DueDateTo { get; set; }
    public string? SearchTerm { get; set; }
    public string? Tags { get; set; }
}
