using SmartBudget.API.Models;

namespace SmartBudget.API.Repositories;

public interface ICategoryRepository
{
    Task<List<Category>> GetAllByUserIdAsync(int userId, string? type = null);
    Task<Category?> GetByIdAndUserIdAsync(int id, int userId);
    Task<bool> ExistsDuplicateAsync(int userId, string name, string type, int? excludeId = null);
    Task<bool> HasTransactionsAsync(int categoryId);
    Task AddAsync(Category category);
    void Remove(Category category);
    Task SaveChangesAsync();
}