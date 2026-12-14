using System.ComponentModel.DataAnnotations;

namespace SmartBudget.API.DTOs;

public class CreateTransactionDto
{
    [Range(0.01, 999999999999999, ErrorMessage = "Số tiền phải lớn hơn 0.")]
    public decimal Amount { get; set; }

    [MaxLength(255, ErrorMessage = "Ghi chú không được vượt quá 255 ký tự.")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày giao dịch.")]
    public DateTime? TransactionDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Danh mục không hợp lệ.")]
    public int CategoryId { get; set; }
}