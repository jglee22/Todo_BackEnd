using Microsoft.EntityFrameworkCore;
using TodoAPI.Models;

namespace TodoAPI.Services;

/// <summary>
/// 페이징 관련 헬퍼 서비스
/// </summary>
public interface IPagingService
{
    Task<PagedResponse<T>> GetPagedDataAsync<T>(
        IQueryable<T> query,
        PagingRequest pagingRequest,
        Func<T, object>? dataSelector = null);
}

public class PagingService : IPagingService
{
    private readonly ILogger<PagingService> _logger;

    public PagingService(ILogger<PagingService> logger)
    {
        _logger = logger;
    }

    public async Task<PagedResponse<T>> GetPagedDataAsync<T>(
        IQueryable<T> query,
        PagingRequest pagingRequest,
        Func<T, object>? dataSelector = null)
    {
        _logger.LogInformation($"페이징 요청 - 페이지: {pagingRequest.Page}, 크기: {pagingRequest.PageSize}, 정렬: {pagingRequest.SortBy} {pagingRequest.SortDirection}");

        // 전체 개수 조회
        var totalCount = await query.CountAsync();

        // 정렬 적용
        query = ApplySorting(query, pagingRequest.SortBy, pagingRequest.SortDirection);

        // 페이징 적용
        var skip = (pagingRequest.Page - 1) * pagingRequest.PageSize;
        var data = await query
            .Skip(skip)
            .Take(pagingRequest.PageSize)
            .ToListAsync();

        // 페이징 정보 계산
        var totalPages = (int)Math.Ceiling((double)totalCount / pagingRequest.PageSize);

        var response = new PagedResponse<T>
        {
            Data = data,
            Page = pagingRequest.Page,
            PageSize = pagingRequest.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = pagingRequest.Page > 1,
            HasNextPage = pagingRequest.Page < totalPages,
            SortBy = pagingRequest.SortBy ?? "CreatedAt",
            SortDirection = pagingRequest.SortDirection ?? "desc"
        };

        _logger.LogInformation($"페이징 결과 - 총 {totalCount}개 항목, {totalPages}페이지 중 {pagingRequest.Page}페이지 반환");

        return response;
    }

    private static IQueryable<T> ApplySorting<T>(IQueryable<T> query, string? sortBy, string? sortDirection)
    {
        if (string.IsNullOrEmpty(sortBy))
        {
            return query;
        }

        var isDescending = sortDirection?.ToLower() == "desc";

        // Todo 엔티티에 대한 정렬 처리
        if (typeof(T) == typeof(Todo))
        {
            return sortBy.ToLower() switch
            {
                "title" => isDescending 
                    ? query.OrderByDescending(x => ((Todo)(object)x!).Title)
                    : query.OrderBy(x => ((Todo)(object)x!).Title),
                "description" => isDescending 
                    ? query.OrderByDescending(x => ((Todo)(object)x!).Description)
                    : query.OrderBy(x => ((Todo)(object)x!).Description),
                "category" => isDescending 
                    ? query.OrderByDescending(x => ((Todo)(object)x!).Category)
                    : query.OrderBy(x => ((Todo)(object)x!).Category),
                "priority" => isDescending 
                    ? query.OrderByDescending(x => ((Todo)(object)x!).Priority)
                    : query.OrderBy(x => ((Todo)(object)x!).Priority),
                "duedate" => isDescending 
                    ? query.OrderByDescending(x => ((Todo)(object)x!).DueDate)
                    : query.OrderBy(x => ((Todo)(object)x!).DueDate),
                "iscompleted" => isDescending 
                    ? query.OrderByDescending(x => ((Todo)(object)x!).IsCompleted)
                    : query.OrderBy(x => ((Todo)(object)x!).IsCompleted),
                "createdat" => isDescending 
                    ? query.OrderByDescending(x => ((Todo)(object)x!).CreatedAt)
                    : query.OrderBy(x => ((Todo)(object)x!).CreatedAt),
                "updatedat" => isDescending 
                    ? query.OrderByDescending(x => ((Todo)(object)x!).UpdatedAt)
                    : query.OrderBy(x => ((Todo)(object)x!).UpdatedAt),
                _ => query.OrderByDescending(x => ((Todo)(object)x!).CreatedAt)
            };
        }

        // 기본 정렬 (CreatedAt 내림차순)
        return query.OrderByDescending(x => ((Todo)(object)x!).CreatedAt);
    }
}
