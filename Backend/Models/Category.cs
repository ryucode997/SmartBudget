using System.ComponentModel.DataAnnotations;

namespace SmartBudget.API.Models;

public class Category
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    // Chỉ nhận "Income" (Thu) hoặc "Expense" (Chi)
    [Required]
    [MaxLength(20)]
    public string Type { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Khóa ngoại (Foreign Key) trỏ về bảng Users
    public int UserId { get; set; }

    // Navigation Properties
    public User User { get; set; } = null!;
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}