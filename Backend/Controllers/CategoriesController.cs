using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBudget.API.DTOs;
using SmartBudget.API.Services;

namespace SmartBudget.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    // GET: api/categories hoặc api/categories?type=Expense
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? type)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var (data, errorMessage) = await _categoryService.GetAllAsync(userId, type);
        if (errorMessage is not null)
        {
            return BadRequest(new { message = errorMessage });
        }

        return Ok(data);
    }

    // GET: api/categories/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var category = await _categoryService.GetByIdAsync(id, userId);
        if (category is null)
        {
            return NotFound(new { message = "Không tìm thấy danh mục." });
        }

        return Ok(category);
    }

    // POST: api/categories
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCategoryDto dto)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var (data, errorMessage) = await _categoryService.CreateAsync(userId, dto);
        if (errorMessage is not null)
        {
            return Conflict(new { message = errorMessage });
        }

        // Chuẩn RESTful: trả về 201 Created kèm Header Location trỏ tới endpoint GetById
        return CreatedAtAction(nameof(GetById), new { id = data!.Id }, data);
    }

    // PUT: api/categories/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryDto dto)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var (data, errorMessage, errorStatusCode) = await _categoryService.UpdateAsync(id, userId, dto);
        if (errorMessage is not null)
        {
            return StatusCode(errorStatusCode, new { message = errorMessage });
        }

        return Ok(data);
    }

    // DELETE: api/categories/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var (success, errorMessage, errorStatusCode) = await _categoryService.DeleteAsync(id, userId);
        if (!success)
        {
            return StatusCode(errorStatusCode, new { message = errorMessage });
        }

        // Chuẩn RESTful: xóa thành công không cần trả thân dữ liệu -> 204 No Content
        return NoContent();
    }

    // Đọc UserId trực tiếp từ thẻ JWT (tuyệt đối không tin UserId gửi từ Client)
    private bool TryGetCurrentUserId(out int userId)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdClaim, out userId);
    }
}