using Microsoft.EntityFrameworkCore;
using SmartBudget.API.Data;
using SmartBudget.API.DTOs;
using SmartBudget.API.Models;

namespace SmartBudget.API.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly AppDbContext _context;

    public TransactionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Transaction>> GetAllByUserIdAsync(int userId, TransactionFilterDto filter)
    {
        // Include giúp EF Core tự động JOIN sang bảng Categories
        var query = _context.Transactions
            .AsNoTracking()
            .Include(t => t.Category)
            .Where(t => t.UserId == userId);

        query = ApplyDateRangeFilter(query, filter.FromDate, filter.ToDate);

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Type))
        {
            query = query.Where(t => t.Category.Type == filter.Type);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var keyword = filter.Search.Trim().ToLower();
            query = query.Where(t =>
                (t.Note != null && t.Note.ToLower().Contains(keyword)) ||
                t.Category.Name.ToLower().Contains(keyword));
        }

        // Giao dịch mới nhất hiện lên đầu danh sách
        return await query
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.Id)
            .ToListAsync();
    }

    public async Task<Transaction?> GetByIdAndUserIdAsync(int id, int userId)
    {
        // Không dùng AsNoTracking để EF Core theo dõi được thay đổi khi Sửa hoặc Xóa
        return await _context.Transactions
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
    }

    public async Task<List<CategorySummaryDto>> GetCategoryBreakdownAsync(
        int userId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var query = _context.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == userId);

        query = ApplyDateRangeFilter(query, fromDate, toDate);

        // Nhờ SQL Server gom nhóm và tính SUM/COUNT ngay tại Database (chỉ 1 câu truy vấn duy nhất)
        return await query
            .GroupBy(t => new { t.CategoryId, t.Category.Name, t.Category.Type })
            .Select(g => new CategorySummaryDto
            {
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.Name,
                CategoryType = g.Key.Type,
                TotalAmount = g.Sum(t => t.Amount),
                TransactionCount = g.Count()
            })
            .OrderByDescending(x => x.TotalAmount)
            .ToListAsync();
    }

    public async Task AddAsync(Transaction transaction)
    {
        await _context.Transactions.AddAsync(transaction);
    }

    public void Remove(Transaction transaction)
    {
        _context.Transactions.Remove(transaction);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    // Tách hàm lọc khoảng ngày dùng chung cho cả Danh sách và Thống kê (nguyên tắc DRY)
    private static IQueryable<Transaction> ApplyDateRangeFilter(
        IQueryable<Transaction> query,
        DateTime? fromDate,
        DateTime? toDate)
    {
        if (fromDate.HasValue)
        {
            var startDate = fromDate.Value.Date;
            query = query.Where(t => t.TransactionDate >= startDate);
        }

        if (toDate.HasValue)
        {
            // Lấy mốc 00:00 của ngày kế tiếp để không bỏ sót giao dịch có giờ/phút trong ngày toDate
            var endExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(t => t.TransactionDate < endExclusive);
        }

        return query;
    }
}