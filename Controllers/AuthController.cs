using Microsoft.AspNetCore.Mvc;
using TodoAPI.Models;
using TodoAPI.Services;
using TodoAPI.Exceptions;

namespace TodoAPI.Controllers;

/// <summary>
/// 인증 관련 API 컨트롤러
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// 사용자 등록
    /// </summary>
    /// <param name="request">등록 요청 데이터</param>
    /// <returns>인증 토큰과 사용자 정보</returns>
    /// <response code="201">성공적으로 등록되었습니다</response>
    /// <response code="400">잘못된 요청 데이터입니다</response>
    /// <response code="409">이미 존재하는 사용자명 또는 이메일입니다</response>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        _logger.LogInformation($"사용자 등록 요청: {request.Username}");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var response = await _authService.RegisterAsync(request);
            return CreatedAtAction(nameof(GetProfile), new { }, response);
        }
        catch (BusinessLogicException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>
    /// 사용자 로그인
    /// </summary>
    /// <param name="request">로그인 요청 데이터</param>
    /// <returns>인증 토큰과 사용자 정보</returns>
    /// <response code="200">성공적으로 로그인되었습니다</response>
    /// <response code="400">잘못된 요청 데이터입니다</response>
    /// <response code="401">인증에 실패했습니다</response>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        _logger.LogInformation($"로그인 요청: {request.UsernameOrEmail}");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var response = await _authService.LoginAsync(request);
            return Ok(response);
        }
        catch (BusinessLogicException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    /// <summary>
    /// 현재 사용자 프로필 조회
    /// </summary>
    /// <returns>사용자 프로필 정보</returns>
    /// <response code="200">성공적으로 프로필을 반환합니다</response>
    /// <response code="401">인증이 필요합니다</response>
    [HttpGet("profile")]
    public async Task<ActionResult<UserResponse>> GetProfile()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { message = "인증이 필요합니다." });
        }

        var user = await _authService.GetUserByIdAsync(userId);
        if (user == null)
        {
            return NotFound(new { message = "사용자를 찾을 수 없습니다." });
        }

        return Ok(user);
    }

    /// <summary>
    /// 토큰 유효성 검증
    /// </summary>
    /// <returns>토큰 유효성 결과</returns>
    /// <response code="200">토큰이 유효합니다</response>
    /// <response code="401">토큰이 유효하지 않습니다</response>
    [HttpGet("validate")]
    public ActionResult ValidateToken()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        var usernameClaim = User.FindFirst(System.Security.Claims.ClaimTypes.Name);
        
        if (userIdClaim == null || usernameClaim == null)
        {
            return Unauthorized(new { message = "토큰이 유효하지 않습니다." });
        }

        return Ok(new 
        { 
            message = "토큰이 유효합니다.",
            userId = userIdClaim.Value,
            username = usernameClaim.Value
        });
    }

    /// <summary>
    /// 테스트용 - 모든 사용자 조회
    /// </summary>
    [HttpGet("test-users")]
    public async Task<ActionResult> TestUsers()
    {
        try
        {
            var users = await _authService.GetAllUsersAsync();
            return Ok(users.Select(u => new { u.Username, u.Email, u.Role, u.IsActive }));
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
