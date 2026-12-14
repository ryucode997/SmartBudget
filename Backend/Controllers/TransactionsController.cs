using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBudget.API.DTOs;
using SmartBudget.API.Services;

namespace SmartBudget.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _transactionService;

    public TransactionsController(ITransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    // GET: api/transactions?fromDate=2026-12-01&toDate=2026-12-31&type=Expense&search=ca phe
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] TransactionFilterDto filter)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var (data, errorMessage) = await _transactionService.GetAllAsync(userId, filter);
        if (errorMessage is not null)
        {
            return BadRequest(new { message = errorMessage });
        }

        return Ok(data);
    }

    // GET: api/transactions/summary?fromDate=2026-12-01&toDate=2026-12-31
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var (data, errorMessage) = await _transactionService.GetSummaryAsync(userId, fromDate, toDate);
        if (errorMessage is not null)
        {
            return BadRequest(new { message = errorMessage });
        }

        return Ok(data);
    }

    // GET: api/transactions/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var transaction = await _transactionService.GetByIdAsync(id, userId);
        if (transaction is null)
        {
            return NotFound(new { message = "Không tìm thấy giao dịch." });
        }

        return Ok(transaction);
    }

    // POST: api/transactions
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTransactionDto dto)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var (data, errorMessage, errorStatusCode) = await _transactionService.CreateAsync(userId, dto);
        if (errorMessage is not null)
        {
            return StatusCode(errorStatusCode, new { message = errorMessage });
        }

        return CreatedAtAction(nameof(GetById), new { id = data!.Id }, data);
    }

    // PUT: api/transactions/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTransactionDto dto)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var (data, errorMessage, errorStatusCode) = await _transactionService.UpdateAsync(id, userId, dto);
        if (errorMessage is not null)
        {
            return StatusCode(errorStatusCode, new { message = errorMessage });
        }

        return Ok(data);
    }

    // DELETE: api/transactions/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var (success, errorMessage, errorStatusCode) = await _transactionService.DeleteAsync(id, userId);
        if (!success)
        {
            return StatusCode(errorStatusCode, new { message = errorMessage });
        }

        return NoContent();
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdClaim, out userId);
    }
}