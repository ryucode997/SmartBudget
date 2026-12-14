using System.ComponentModel.DataAnnotations;

namespace SmartBudget.API.Models;

public class Transaction
{
    public int Id { get; set; }

    public decimal Amount { get; set; }

    [MaxLength(255)]
    public string? Note { get; set; }

    public DateTime TransactionDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Khóa ngoại trỏ về bảng Categories
    public int CategoryId { get; set; }

    // Khóa ngoại trỏ về bảng Users
    public int UserId { get; set; }

    // Navigation Properties: Phía "Nhiều" trỏ ngược về phía "1"
    public Category Category { get; set; } = null!;
    public User User { get; set; } = null!;
}