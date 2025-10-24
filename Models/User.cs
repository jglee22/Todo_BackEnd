using System.ComponentModel.DataAnnotations;

namespace TodoAPI.Models;

/// <summary>
/// 사용자 역할 열거형
/// </summary>
public enum UserRole
{
    User = 1,    // 일반 사용자
    Admin = 2    // 관리자
}

/// <summary>
/// 사용자 모델
/// </summary>
public class User
{
    public int Id { get; set; }

    [Required(ErrorMessage = "사용자명은 필수입니다.")]
    [StringLength(50, ErrorMessage = "사용자명은 50자를 초과할 수 없습니다.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "이메일은 필수입니다.")]
    [EmailAddress(ErrorMessage = "올바른 이메일 형식이 아닙니다.")]
    [StringLength(100, ErrorMessage = "이메일은 100자를 초과할 수 없습니다.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "비밀번호는 필수입니다.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "비밀번호는 6자 이상 100자 이하여야 합니다.")]
    public string PasswordHash { get; set; } = string.Empty;

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? LastLoginAt { get; set; }

    public bool IsActive { get; set; } = true;

    [Required]
    public UserRole Role { get; set; } = UserRole.User;
}

/// <summary>
/// 사용자 등록 요청 DTO
/// </summary>
public class RegisterRequest
{
    [Required(ErrorMessage = "사용자명은 필수입니다.")]
    [StringLength(50, ErrorMessage = "사용자명은 50자를 초과할 수 없습니다.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "이메일은 필수입니다.")]
    [EmailAddress(ErrorMessage = "올바른 이메일 형식이 아닙니다.")]
    [StringLength(100, ErrorMessage = "이메일은 100자를 초과할 수 없습니다.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "비밀번호는 필수입니다.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "비밀번호는 6자 이상 100자 이하여야 합니다.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "비밀번호 확인은 필수입니다.")]
    [Compare("Password", ErrorMessage = "비밀번호와 비밀번호 확인이 일치하지 않습니다.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? FirstName { get; set; }

    public string? LastName { get; set; }
}

/// <summary>
/// 로그인 요청 DTO
/// </summary>
public class LoginRequest
{
    [Required(ErrorMessage = "사용자명 또는 이메일은 필수입니다.")]
    public string UsernameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "비밀번호는 필수입니다.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// 인증 응답 DTO
/// </summary>
public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresIn { get; set; }
    public UserResponse User { get; set; } = new();
}

/// <summary>
/// 사용자 응답 DTO
/// </summary>
public class UserResponse
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; }
    public UserRole Role { get; set; }
    public string RoleName { get; set; } = string.Empty;
}
