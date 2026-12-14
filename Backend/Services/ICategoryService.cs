using SmartBudget.API.DTOs;

namespace SmartBudget.API.Services;

public interface ICategoryService
{
    Task<(List<CategoryResponseDto>? Data, string? ErrorMessage)> GetAllAsync(int userId, string? type = null);
    Task<CategoryResponseDto?> GetByIdAsync(int id, int userId);
    Task<(CategoryResponseDto? Data, string? ErrorMessage)> CreateAsync(int userId, CreateCategoryDto dto);
    Task<(CategoryResponseDto? Data, string? ErrorMessage, int ErrorStatusCode)> UpdateAsync(int id, int userId, UpdateCategoryDto dto);
    Task<(bool Success, string? ErrorMessage, int ErrorStatusCode)> DeleteAsync(int id, int userId);
}