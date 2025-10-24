using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Models;

/// <summary>
/// 페이징 요청 DTO
/// </summary>
public class PagingRequest
{
    /// <summary>
    /// 페이지 번호 (1부터 시작)
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "페이지 번호는 1 이상이어야 합니다.")]
    public int Page { get; set; } = 1;

    /// <summary>
    /// 페이지당 항목 수
    /// </summary>
    [Range(1, 100, ErrorMessage = "페이지 크기는 1-100 사이여야 합니다.")]
    public int PageSize { get; set; } = 10;

    /// <summary>
    /// 정렬 필드
    /// </summary>
    public string? SortBy { get; set; } = "CreatedAt";

    /// <summary>
    /// 정렬 방향 (asc, desc)
    /// </summary>
    public string? SortDirection { get; set; } = "desc";
}

/// <summary>
/// 페이징 응답 DTO
/// </summary>
public class PagedResponse<T>
{
    /// <summary>
    /// 데이터 목록
    /// </summary>
    public IEnumerable<T> Data { get; set; } = Enumerable.Empty<T>();

    /// <summary>
    /// 현재 페이지 번호
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// 페이지당 항목 수
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// 전체 항목 수
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// 전체 페이지 수
    /// </summary>
    public int TotalPages { get; set; }

    /// <summary>
    /// 이전 페이지 존재 여부
    /// </summary>
    public bool HasPreviousPage { get; set; }

    /// <summary>
    /// 다음 페이지 존재 여부
    /// </summary>
    public bool HasNextPage { get; set; }

    /// <summary>
    /// 정렬 정보
    /// </summary>
    public string SortBy { get; set; } = string.Empty;

    /// <summary>
    /// 정렬 방향
    /// </summary>
    public string SortDirection { get; set; } = string.Empty;
}

/// <summary>
/// Todo 페이징 요청 DTO (필터링 + 페이징)
/// </summary>
public class TodoPagingRequest : PagingRequest
{
    /// <summary>
    /// 카테고리 필터
    /// </summary>
    public Category? Category { get; set; }

    /// <summary>
    /// 우선순위 필터
    /// </summary>
    public Priority? Priority { get; set; }

    /// <summary>
    /// 완료 상태 필터
    /// </summary>
    public bool? IsCompleted { get; set; }

    /// <summary>
    /// 상태 필터
    /// </summary>
    public TodoStatus? Status { get; set; }

    /// <summary>
    /// 마감일 시작 범위
    /// </summary>
    public DateTime? DueDateFrom { get; set; }

    /// <summary>
    /// 마감일 종료 범위
    /// </summary>
    public DateTime? DueDateTo { get; set; }

    /// <summary>
    /// 검색어 (제목 또는 설명)
    /// </summary>
    public string? SearchTerm { get; set; }

    /// <summary>
    /// 태그 필터
    /// </summary>
    public string? Tags { get; set; }
}
