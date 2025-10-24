using Microsoft.EntityFrameworkCore;
using TodoAPI.Data;
using TodoAPI.Models;
using TodoAPI.Exceptions;
using System.Security.Cryptography;
using System.Text;

namespace TodoAPI.Services;

/// <summary>
/// 인증 관련 비즈니스 로직 서비스
/// </summary>
public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<UserResponse?> GetUserByIdAsync(int userId);
    Task<bool> ValidateUserAsync(string usernameOrEmail, string password);
    Task<List<User>> GetAllUsersAsync();
}

public class AuthService : IAuthService
{
    private readonly TodoDbContext _context;
    private readonly IJwtService _jwtService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(TodoDbContext context, IJwtService jwtService, ILogger<AuthService> logger)
    {
        _context = context;
        _jwtService = jwtService;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        _logger.LogInformation($"사용자 등록 요청: {request.Username}");

        // 사용자명 중복 확인
        if (await _context.Users.AnyAsync(u => u.Username == request.Username))
        {
            throw new BusinessLogicException("이미 사용 중인 사용자명입니다.");
        }

        // 이메일 중복 확인
        if (await _context.Users.AnyAsync(u => u.Email == request.Email))
        {
            throw new BusinessLogicException("이미 사용 중인 이메일입니다.");
        }

        // 비밀번호 해시화
        var passwordHash = HashPassword(request.Password);

        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = passwordHash,
            FirstName = request.FirstName,
            LastName = request.LastName,
            CreatedAt = DateTime.Now,
            IsActive = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // JWT 토큰 생성
        var token = _jwtService.GenerateToken(user);

        _logger.LogInformation($"사용자 등록 완료: {user.Username} (ID: {user.Id})");

        return new AuthResponse
        {
            Token = token,
            TokenType = "Bearer",
            ExpiresIn = 3600, // 1시간
            User = new UserResponse
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt,
                IsActive = user.IsActive,
                Role = user.Role,
                RoleName = GetRoleName(user.Role)
            }
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        _logger.LogInformation($"로그인 요청: {request.UsernameOrEmail}");

        var user = await _context.Users
            .FirstOrDefaultAsync(u => 
                (u.Username == request.UsernameOrEmail || u.Email == request.UsernameOrEmail) 
                && u.IsActive);

        if (user == null || !VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new BusinessLogicException("사용자명 또는 비밀번호가 올바르지 않습니다.");
        }

        // 마지막 로그인 시간 업데이트
        user.LastLoginAt = DateTime.Now;
        await _context.SaveChangesAsync();

        // JWT 토큰 생성
        var token = _jwtService.GenerateToken(user);

        _logger.LogInformation($"로그인 성공: {user.Username} (ID: {user.Id})");

        return new AuthResponse
        {
            Token = token,
            TokenType = "Bearer",
            ExpiresIn = 3600, // 1시간
            User = new UserResponse
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt,
                IsActive = user.IsActive,
                Role = user.Role,
                RoleName = GetRoleName(user.Role)
            }
        };
    }

    public async Task<UserResponse?> GetUserByIdAsync(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        
        if (user == null)
        {
            return null;
        }

        return new UserResponse
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            IsActive = user.IsActive,
            Role = user.Role,
            RoleName = GetRoleName(user.Role)
        };
    }

    public async Task<bool> ValidateUserAsync(string usernameOrEmail, string password)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => 
                (u.Username == usernameOrEmail || u.Email == usernameOrEmail) 
                && u.IsActive);

        return user != null && VerifyPassword(password, user.PasswordHash);
    }

    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var salt = "TodoAPI_Salt_2024"; // 실제 프로덕션에서는 랜덤 솔트 사용
        var saltedPassword = password + salt;
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(saltedPassword));
        return Convert.ToBase64String(hashedBytes);
    }

    private static bool VerifyPassword(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }

    private static string GetRoleName(UserRole role)
    {
        return role switch
        {
            UserRole.User => "사용자",
            UserRole.Admin => "관리자",
            _ => "사용자"
        };
    }

    public async Task<List<User>> GetAllUsersAsync()
    {
        return await _context.Users.ToListAsync();
    }
}
