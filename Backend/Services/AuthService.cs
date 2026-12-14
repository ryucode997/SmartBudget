using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using SmartBudget.API.DTOs;
using SmartBudget.API.Models;
using SmartBudget.API.Repositories;

namespace SmartBudget.API.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IConfiguration _configuration;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher<User> passwordHasher,
        IConfiguration configuration)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }

    public async Task<(AuthResponseDto? Data, string? ErrorMessage)> RegisterAsync(RegisterDto dto)
    {
        // Chuẩn hóa email: xóa khoảng trắng thừa và đưa về chữ thường
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

        if (await _userRepository.ExistsByEmailAsync(normalizedEmail))
        {
            return (null, "Email này đã được đăng ký.");
        }

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = normalizedEmail,
            CreatedAt = DateTime.UtcNow
        };

        // Băm mật khẩu 1 chiều bằng PBKDF2 + Salt ngẫu nhiên có sẵn của ASP.NET Core
        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        var authResponse = GenerateAuthResponse(user);
        return (authResponse, null);
    }

    public async Task<(AuthResponseDto? Data, string? ErrorMessage)> LoginAsync(LoginDto dto)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(normalizedEmail);

        if (user is null)
        {
            return (null, "Email hoặc mật khẩu không đúng.");
        }

        var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        if (verifyResult == PasswordVerificationResult.Failed)
        {
            return (null, "Email hoặc mật khẩu không đúng.");
        }

        var authResponse = GenerateAuthResponse(user);
        return (authResponse, null);
    }

    private AuthResponseDto GenerateAuthResponse(User user)
    {
        var jwtKey = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Chưa cấu hình 'Jwt:Key' trong User Secrets.");
        var jwtIssuer = _configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("Chưa cấu hình 'Jwt:Issuer' trong appsettings.json.");
        var jwtAudience = _configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("Chưa cấu hình 'Jwt:Audience' trong appsettings.json.");
        var expireMinutes = _configuration.GetValue<int>("Jwt:ExpireMinutes", 60);

        var expiresAt = DateTime.UtcNow.AddMinutes(expireMinutes);

        // Các thông tin (Claims) gắn bên trong thẻ JWT
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Tạo chìa khóa và chữ ký điện tử HMAC-SHA256
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials
        );

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expiresAt,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email
        };
    }
}