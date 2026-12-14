using SmartBudget.API.DTOs;

namespace SmartBudget.API.Services;

public interface IAuthService
{
    Task<(AuthResponseDto? Data, string? ErrorMessage)> RegisterAsync(RegisterDto dto);
    Task<(AuthResponseDto? Data, string? ErrorMessage)> LoginAsync(LoginDto dto);
}