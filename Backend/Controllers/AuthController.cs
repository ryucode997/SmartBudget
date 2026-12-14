using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBudget.API.DTOs;
using SmartBudget.API.Services;

namespace SmartBudget.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var (data, errorMessage) = await _authService.RegisterAsync(dto);

        if (errorMessage is not null)
        {
            // HTTP 409 Conflict: Trùng dữ liệu (email đã tồn tại)
            return Conflict(new { message = errorMessage });
        }

        // HTTP 201 Created: Tạo tài khoản mới thành công
        return StatusCode(StatusCodes.Status201Created, data);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var (data, errorMessage) = await _authService.LoginAsync(dto);

        if (errorMessage is not null)
        {
            // HTTP 401 Unauthorized: Sai thông tin xác thực
            return Unauthorized(new { message = errorMessage });
        }

        return Ok(data);
    }

    // Endpoint có khóa bảo vệ: Bắt buộc phải gửi kèm JWT hợp lệ mới gọi được
    [Authorize]
    [HttpGet("me")]
    public IActionResult GetCurrentUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var fullName = User.FindFirstValue(ClaimTypes.Name);
        var email = User.FindFirstValue(ClaimTypes.Email);

        return Ok(new
        {
            userId,
            fullName,
            email
        });
    }
}