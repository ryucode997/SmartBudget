using Microsoft.EntityFrameworkCore;
using SmartBudget.API.Data;
using SmartBudget.API.Models;

namespace SmartBudget.API.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _context;

    public CategoryRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Category>> GetAllByUserIdAsync(int userId, string? type = null)
    {
        // Xây dựng câu truy vấn từng bước (chưa gọi xuống SQL Server ngay)
        var query = _context.Categories
            .AsNoTracking()
            .Where(c => c.UserId == userId);

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(c => c.Type == type);
        }

        // Chỉ khi gặp ToListAsync(), EF Core mới gửi 1 câu SQL duy nhất xuống Database
        return await query
            .OrderBy(c => c.Type)
            .ThenBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<Category?> GetByIdAndUserIdAsync(int id, int userId)
    {
        // Không dùng AsNoTracking ở đây vì hàm này còn dùng cho thao tác Sửa và Xóa
        return await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);
    }

    public async Task<bool> ExistsDuplicateAsync(int userId, string name, string type, int? excludeId = null)
    {
        var normalizedName = name.Trim().ToLower();

        var query = _context.Categories.Where(c =>
            c.UserId == userId &&
            c.Type == type &&
            c.Name.ToLower() == normalizedName);

        // Khi cập nhật (PUT), bỏ qua chính bản ghi đang sửa để không tự báo trùng với chính nó
        if (excludeId.HasValue)
        {
            query = query.Where(c => c.Id != excludeId.Value);
        }

        return await query.AnyAsync();
    }

    public async Task<bool> HasTransactionsAsync(int categoryId)
    {
        return await _context.Transactions
            .AnyAsync(t => t.CategoryId == categoryId);
    }

    public async Task AddAsync(Category category)
    {
        await _context.Categories.AddAsync(category);
    }

    public void Remove(Category category)
    {
        _context.Categories.Remove(category);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}