using Microsoft.AspNetCore.Http;
using SmartBudget.API.DTOs;
using SmartBudget.API.Models;
using SmartBudget.API.Repositories;

namespace SmartBudget.API.Services;

public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly ICategoryRepository _categoryRepository;

    public TransactionService(
        ITransactionRepository transactionRepository,
        ICategoryRepository categoryRepository)
    {
        _transactionRepository = transactionRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<(List<TransactionResponseDto>? Data, string? ErrorMessage)> GetAllAsync(
        int userId,
        TransactionFilterDto filter)
    {
        if (filter.FromDate.HasValue && filter.ToDate.HasValue &&
            filter.FromDate.Value.Date > filter.ToDate.Value.Date)
        {
            return (null, "Ngày bắt đầu (fromDate) không được lớn hơn ngày kết thúc (toDate).");
        }

        string? normalizedType = null;
        if (!string.IsNullOrWhiteSpace(filter.Type))
        {
            var trimmedType = filter.Type.Trim();
            if (trimmedType != "Income" && trimmedType != "Expense")
            {
                return (null, "Tham số lọc 'type' chỉ chấp nhận 'Income' hoặc 'Expense'.");
            }

            normalizedType = trimmedType;
        }

        var normalizedFilter = new TransactionFilterDto
        {
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            CategoryId = filter.CategoryId,
            Type = normalizedType,
            Search = filter.Search
        };

        var transactions = await _transactionRepository.GetAllByUserIdAsync(userId, normalizedFilter);
        var result = transactions.Select(t => MapToResponseDto(t)).ToList();

        return (result, null);
    }

    public async Task<TransactionResponseDto?> GetByIdAsync(int id, int userId)
    {
        var transaction = await _transactionRepository.GetByIdAndUserIdAsync(id, userId);
        return transaction is null ? null : MapToResponseDto(transaction);
    }

    public async Task<(TransactionSummaryDto? Data, string? ErrorMessage)> GetSummaryAsync(
        int userId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue &&
            fromDate.Value.Date > toDate.Value.Date)
        {
            return (null, "Ngày bắt đầu (fromDate) không được lớn hơn ngày kết thúc (toDate).");
        }

        // Chỉ 1 câu SQL GROUP BY duy nhất từ Repository, sau đó tổng hợp thành số liệu Dashboard
        var breakdown = await _transactionRepository.GetCategoryBreakdownAsync(userId, fromDate, toDate);

        var totalIncome = breakdown
            .Where(x => x.CategoryType == "Income")
            .Sum(x => x.TotalAmount);

        var totalExpense = breakdown
            .Where(x => x.CategoryType == "Expense")
            .Sum(x => x.TotalAmount);

        var summary = new TransactionSummaryDto
        {
            TotalIncome = totalIncome,
            TotalExpense = totalExpense,
            Balance = totalIncome - totalExpense,
            TransactionCount = breakdown.Sum(x => x.TransactionCount),
            CategoryBreakdown = breakdown
        };

        return (summary, null);
    }

    public async Task<(TransactionResponseDto? Data, string? ErrorMessage, int ErrorStatusCode)> CreateAsync(
        int userId,
        CreateTransactionDto dto)
    {
        if (!dto.TransactionDate.HasValue)
        {
            return (null, "Vui lòng chọn ngày giao dịch.", StatusCodes.Status400BadRequest);
        }

        // Chống IDOR chéo bảng: đảm bảo CategoryId tồn tại và thuộc chính chủ
        var category = await _categoryRepository.GetByIdAndUserIdAsync(dto.CategoryId, userId);
        if (category is null)
        {
            return (
                null,
                "Danh mục không tồn tại hoặc không thuộc quyền sở hữu của bạn.",
                StatusCodes.Status400BadRequest);
        }

        var transaction = new Transaction
        {
            Amount = dto.Amount,
            Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim(),
            TransactionDate = dto.TransactionDate.Value,
            CategoryId = category.Id,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        await _transactionRepository.AddAsync(transaction);
        await _transactionRepository.SaveChangesAsync();

        // Truyền luôn đối tượng category vừa lấy được để điền CategoryName & CategoryType mà không cần truy vấn DB lần 2
        return (MapToResponseDto(transaction, category), null, StatusCodes.Status201Created);
    }

    public async Task<(TransactionResponseDto? Data, string? ErrorMessage, int ErrorStatusCode)> UpdateAsync(
        int id,
        int userId,
        UpdateTransactionDto dto)
    {
        if (!dto.TransactionDate.HasValue)
        {
            return (null, "Vui lòng chọn ngày giao dịch.", StatusCodes.Status400BadRequest);
        }

        var transaction = await _transactionRepository.GetByIdAndUserIdAsync(id, userId);
        if (transaction is null)
        {
            return (null, "Không tìm thấy giao dịch.", StatusCodes.Status404NotFound);
        }

        // Kiểm tra lại danh mục mới (phòng trường hợp đổi sang CategoryId không hợp lệ hoặc của người khác)
        var category = await _categoryRepository.GetByIdAndUserIdAsync(dto.CategoryId, userId);
        if (category is null)
        {
            return (
                null,
                "Danh mục không tồn tại hoặc không thuộc quyền sở hữu của bạn.",
                StatusCodes.Status400BadRequest);
        }

        transaction.Amount = dto.Amount;
        transaction.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
        transaction.TransactionDate = dto.TransactionDate.Value;
        transaction.CategoryId = category.Id;

        await _transactionRepository.SaveChangesAsync();

        return (MapToResponseDto(transaction, category), null, StatusCodes.Status200OK);
    }

    public async Task<(bool Success, string? ErrorMessage, int ErrorStatusCode)> DeleteAsync(int id, int userId)
    {
        var transaction = await _transactionRepository.GetByIdAndUserIdAsync(id, userId);
        if (transaction is null)
        {
            return (false, "Không tìm thấy giao dịch.", StatusCodes.Status404NotFound);
        }

        _transactionRepository.Remove(transaction);
        await _transactionRepository.SaveChangesAsync();

        return (true, null, StatusCodes.Status204NoContent);
    }

    private static TransactionResponseDto MapToResponseDto(Transaction transaction, Category? categoryOverride = null)
    {
        var category = categoryOverride ?? transaction.Category;

        return new TransactionResponseDto
        {
            Id = transaction.Id,
            Amount = transaction.Amount,
            Note = transaction.Note,
            TransactionDate = transaction.TransactionDate,
            CreatedAt = transaction.CreatedAt,
            CategoryId = transaction.CategoryId,
            CategoryName = category.Name,
            CategoryType = category.Type
        };
    }
}