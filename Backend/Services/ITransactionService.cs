using SmartBudget.API.DTOs;

namespace SmartBudget.API.Services;

public interface ITransactionService
{
    Task<(List<TransactionResponseDto>? Data, string? ErrorMessage)> GetAllAsync(int userId, TransactionFilterDto filter);
    Task<TransactionResponseDto?> GetByIdAsync(int id, int userId);
    Task<(TransactionSummaryDto? Data, string? ErrorMessage)> GetSummaryAsync(int userId, DateTime? fromDate, DateTime? toDate);
    Task<(TransactionResponseDto? Data, string? ErrorMessage, int ErrorStatusCode)> CreateAsync(int userId, CreateTransactionDto dto);
    Task<(TransactionResponseDto? Data, string? ErrorMessage, int ErrorStatusCode)> UpdateAsync(int id, int userId, UpdateTransactionDto dto);
    Task<(bool Success, string? ErrorMessage, int ErrorStatusCode)> DeleteAsync(int id, int userId);
}