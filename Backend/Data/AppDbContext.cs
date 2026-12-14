using Microsoft.EntityFrameworkCore;
using SmartBudget.API.Models;

namespace SmartBudget.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Khai báo 3 bảng tương ứng trong SQL Server
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Cấu hình bảng Users
        modelBuilder.Entity<User>(entity =>
        {
            // Đảm bảo không có 2 tài khoản trùng Email
            entity.HasIndex(u => u.Email).IsUnique();

            // Tự động gán giờ UTC ở tầng SQL Server nếu không truyền giá trị
            entity.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        // 2. Cấu hình bảng Categories
        modelBuilder.Entity<Category>(entity =>
        {
            // Ràng buộc cột Type chỉ được nhận đúng 2 giá trị hợp lệ
            entity.ToTable(t =>
                t.HasCheckConstraint("CK_Categories_Type", "[Type] IN ('Income', 'Expense')"));

            entity.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Quan hệ 1 User - Nhiều Categories
            entity.HasOne(c => c.User)
                .WithMany(u => u.Categories)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 3. Cấu hình bảng Transactions
        modelBuilder.Entity<Transaction>(entity =>
        {
            // Khớp chuẩn DECIMAL(18, 2) cho tiền tệ, tránh cảnh báo mất số lẻ
            entity.Property(t => t.Amount).HasPrecision(18, 2);

            // Chặn tuyệt đối số tiền bằng 0 hoặc số âm ngay từ Database
            entity.ToTable(t =>
                t.HasCheckConstraint("CK_Transactions_Amount", "[Amount] > 0"));

            entity.Property(t => t.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Quan hệ 1 Category - Nhiều Transactions
            entity.HasOne(t => t.Category)
                .WithMany(c => c.Transactions)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Quan hệ 1 User - Nhiều Transactions
            entity.HasOne(t => t.User)
                .WithMany(u => u.Transactions)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}