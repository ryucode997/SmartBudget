using Microsoft.AspNetCore.Http;
using SmartBudget.API.DTOs;
using SmartBudget.API.Models;
using SmartBudget.API.Repositories;

namespace SmartBudget.API.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<(List<CategoryResponseDto>? Data, string? ErrorMessage)> GetAllAsync(int userId, string? type = null)
    {
        string? normalizedType = null;

        if (!string.IsNullOrWhiteSpace(type))
        {
            var trimmedType = type.Trim();
            if (trimmedType != "Income" && trimmedType != "Expense")
            {
                return (null, "Tham số lọc 'type' chỉ chấp nhận 'Income' hoặc 'Expense'.");
            }

            normalizedType = trimmedType;
        }

        var categories = await _categoryRepository.GetAllByUserIdAsync(userId, normalizedType);
        var result = categories.Select(MapToResponseDto).ToList();

        return (result, null);
    }

    public async Task<CategoryResponseDto?> GetByIdAsync(int id, int userId)
    {
        var category = await _categoryRepository.GetByIdAndUserIdAsync(id, userId);
        return category is null ? null : MapToResponseDto(category);
    }

    public async Task<(CategoryResponseDto? Data, string? ErrorMessage)> CreateAsync(int userId, CreateCategoryDto dto)
    {
        var trimmedName = dto.Name.Trim();

        if (await _categoryRepository.ExistsDuplicateAsync(userId, trimmedName, dto.Type))
        {
            return (null, $"Danh mục '{trimmedName}' ({dto.Type}) đã tồn tại.");
        }

        var category = new Category
        {
            Name = trimmedName,
            Type = dto.Type,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        await _categoryRepository.AddAsync(category);
        await _categoryRepository.SaveChangesAsync();

        return (MapToResponseDto(category), null);
    }

    public async Task<(CategoryResponseDto? Data, string? ErrorMessage, int ErrorStatusCode)> UpdateAsync(
        int id,
        int userId,
        UpdateCategoryDto dto)
    {
        var category = await _categoryRepository.GetByIdAndUserIdAsync(id, userId);
        if (category is null)
        {
            return (null, "Không tìm thấy danh mục.", StatusCodes.Status404NotFound);
        }

        var trimmedName = dto.Name.Trim();

        // Bảo vệ tính toàn vẹn số liệu: không cho đổi Thu <-> Chi nếu danh mục đã phát sinh giao dịch
        if (category.Type != dto.Type && await _categoryRepository.HasTransactionsAsync(id))
        {
            return (
                null,
                "Không thể đổi loại (Income/Expense) vì danh mục này đã có giao dịch phát sinh.",
                StatusCodes.Status409Conflict);
        }

        // Truyền excludeId = id để không tự báo trùng với chính bản ghi đang sửa
        if (await _categoryRepository.ExistsDuplicateAsync(userId, trimmedName, dto.Type, excludeId: id))
        {
            return (null, $"Danh mục '{trimmedName}' ({dto.Type}) đã tồn tại.", StatusCodes.Status409Conflict);
        }

        category.Name = trimmedName;
        category.Type = dto.Type;

        await _categoryRepository.SaveChangesAsync();

        return (MapToResponseDto(category), null, StatusCodes.Status200OK);
    }

    public async Task<(bool Success, string? ErrorMessage, int ErrorStatusCode)> DeleteAsync(int id, int userId)
    {
        var category = await _categoryRepository.GetByIdAndUserIdAsync(id, userId);
        if (category is null)
        {
            return (false, "Không tìm thấy danh mục.", StatusCodes.Status404NotFound);
        }

        if (await _categoryRepository.HasTransactionsAsync(id))
        {
            return (
                false,
                "Không thể xóa danh mục đang có giao dịch. Hãy xóa hoặc chuyển các giao dịch trước.",
                StatusCodes.Status409Conflict);
        }

        _categoryRepository.Remove(category);
        await _categoryRepository.SaveChangesAsync();

        return (true, null, StatusCodes.Status204NoContent);
    }

    // Hàm dùng chung để chuyển từ Model sang DTO (nguyên tắc DRY - Don't Repeat Yourself)
    private static CategoryResponseDto MapToResponseDto(Category category)
    {
        return new CategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name,
            Type = category.Type,
            CreatedAt = category.CreatedAt
        };
    }
}