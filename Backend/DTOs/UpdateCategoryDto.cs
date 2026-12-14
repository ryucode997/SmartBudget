using System.ComponentModel.DataAnnotations;

namespace SmartBudget.API.DTOs;

public class UpdateCategoryDto
{
    [Required(ErrorMessage = "Vui lòng nhập tên danh mục.")]
    [MaxLength(100, ErrorMessage = "Tên danh mục không được vượt quá 100 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn loại danh mục.")]
    [RegularExpression("^(Income|Expense)$", ErrorMessage = "Loại danh mục chỉ được là 'Income' hoặc 'Expense'.")]
    public string Type { get; set; } = string.Empty;
}
