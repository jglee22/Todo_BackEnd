using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace TodoAPI.Exceptions;

/// <summary>
/// 모델 검증 실패 시 발생하는 예외
/// </summary>
public class ValidationException : Exception
{
    public Dictionary<string, string[]> Errors { get; }

    public ValidationException(Dictionary<string, string[]> errors) 
        : base("모델 검증에 실패했습니다.")
    {
        Errors = errors;
    }

    public ValidationException(string propertyName, string errorMessage)
        : base("모델 검증에 실패했습니다.")
    {
        Errors = new Dictionary<string, string[]>
        {
            [propertyName] = new[] { errorMessage }
        };
    }
}

/// <summary>
/// 리소스를 찾을 수 없을 때 발생하는 예외
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string resourceName, object key)
        : base($"{resourceName} with key '{key}' was not found.")
    {
        ResourceName = resourceName;
        Key = key;
    }

    public string ResourceName { get; }
    public object Key { get; }
}

/// <summary>
/// 비즈니스 로직 위반 시 발생하는 예외
/// </summary>
public class BusinessLogicException : Exception
{
    public BusinessLogicException(string message) : base(message)
    {
    }

    public BusinessLogicException(string message, Exception innerException) 
        : base(message, innerException)
    {
    }
}
