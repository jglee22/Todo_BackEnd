using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TodoAPI.Exceptions;

namespace TodoAPI.Middleware;

/// <summary>
/// 전역 예외 처리 미들웨어
/// 모든 예외를 캐치하여 표준화된 에러 응답을 반환합니다.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "처리되지 않은 예외가 발생했습니다. RequestId: {RequestId}", 
                context.TraceIdentifier);
            
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var problemDetails = exception switch
        {
            ValidationException validationEx => CreateValidationProblemDetails(
                HttpStatusCode.BadRequest,
                "모델 검증 실패",
                "요청 데이터의 유효성 검사에 실패했습니다.",
                validationEx.Errors,
                context.TraceIdentifier),
            
            NotFoundException notFoundEx => CreateProblemDetails(
                HttpStatusCode.NotFound,
                "리소스를 찾을 수 없습니다",
                notFoundEx.Message,
                context.TraceIdentifier),
            
            BusinessLogicException businessEx => CreateProblemDetails(
                HttpStatusCode.BadRequest,
                "비즈니스 로직 오류",
                businessEx.Message,
                context.TraceIdentifier),
            
            ArgumentNullException => CreateProblemDetails(
                HttpStatusCode.BadRequest,
                "필수 값이 누락되었습니다",
                exception.Message,
                context.TraceIdentifier),
            
            ArgumentException => CreateProblemDetails(
                HttpStatusCode.BadRequest,
                "잘못된 요청",
                exception.Message,
                context.TraceIdentifier),
            
            InvalidOperationException => CreateProblemDetails(
                HttpStatusCode.BadRequest,
                "잘못된 작업",
                exception.Message,
                context.TraceIdentifier),
            
            UnauthorizedAccessException => CreateProblemDetails(
                HttpStatusCode.Unauthorized,
                "인증이 필요합니다",
                "이 작업을 수행하려면 로그인이 필요합니다.",
                context.TraceIdentifier),
            
            NotImplementedException => CreateProblemDetails(
                HttpStatusCode.NotImplemented,
                "구현되지 않은 기능",
                "이 기능은 아직 구현되지 않았습니다.",
                context.TraceIdentifier),
            
            TimeoutException => CreateProblemDetails(
                HttpStatusCode.RequestTimeout,
                "요청 시간 초과",
                "요청 처리 시간이 초과되었습니다.",
                context.TraceIdentifier),
            
            _ => CreateProblemDetails(
                HttpStatusCode.InternalServerError,
                "서버 내부 오류",
                "예상치 못한 오류가 발생했습니다. 관리자에게 문의하세요.",
                context.TraceIdentifier)
        };

        context.Response.StatusCode = (int)problemDetails.Status!;

        var json = JsonSerializer.Serialize(problemDetails, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        });

        await context.Response.WriteAsync(json);
    }

    private static ProblemDetails CreateProblemDetails(
        HttpStatusCode statusCode,
        string title,
        string detail,
        string traceId)
    {
        return new ProblemDetails
        {
            Status = (int)statusCode,
            Type = GetErrorType(statusCode),
            Title = title,
            Detail = detail,
            Instance = traceId,
            Extensions =
            {
                ["traceId"] = traceId,
                ["timestamp"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
            }
        };
    }

    private static ValidationProblemDetails CreateValidationProblemDetails(
        HttpStatusCode statusCode,
        string title,
        string detail,
        Dictionary<string, string[]> errors,
        string traceId)
    {
        return new ValidationProblemDetails(errors)
        {
            Status = (int)statusCode,
            Type = GetErrorType(statusCode),
            Title = title,
            Detail = detail,
            Instance = traceId,
            Extensions =
            {
                ["traceId"] = traceId,
                ["timestamp"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
            }
        };
    }

    private static string GetErrorType(HttpStatusCode statusCode)
    {
        return statusCode switch
        {
            HttpStatusCode.BadRequest => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
            HttpStatusCode.Unauthorized => "https://tools.ietf.org/html/rfc7235#section-3.1",
            HttpStatusCode.Forbidden => "https://tools.ietf.org/html/rfc7231#section-6.5.3",
            HttpStatusCode.NotFound => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
            HttpStatusCode.RequestTimeout => "https://tools.ietf.org/html/rfc7231#section-6.5.7",
            HttpStatusCode.InternalServerError => "https://tools.ietf.org/html/rfc7231#section-6.6.1",
            HttpStatusCode.NotImplemented => "https://tools.ietf.org/html/rfc7231#section-6.6.2",
            _ => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
        };
    }
}
