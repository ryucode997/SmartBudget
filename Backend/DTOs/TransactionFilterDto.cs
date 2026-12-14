namespace SmartBudget.API.DTOs;

public class TransactionFilterDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? CategoryId { get; set; }
    public string? Type { get; set; }
    public string? Search { get; set; }
}