using SmartBudget.API.DTOs;
using SmartBudget.API.Models;

namespace SmartBudget.API.Repositories;

public interface ITransactionRepository
{
    Task<List<Transaction>> GetAllByUserIdAsync(int userId, TransactionFilterDto filter);
    Task<Transaction?> GetByIdAndUserIdAsync(int id, int userId);
    Task<List<CategorySummaryDto>> GetCategoryBreakdownAsync(int userId, DateTime? fromDate, DateTime? toDate);
    Task AddAsync(Transaction transaction);
    void Remove(Transaction transaction);
    Task SaveChangesAsync();
}