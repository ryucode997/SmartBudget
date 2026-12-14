using System.Text.Json;

namespace SmartBudget.API.Middlewares;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    // Dùng chung 1 cấu hình serialize camelCase để khớp chuẩn JSON của ASP.NET Core & api.js
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // Chuyển request đi tiếp qua các Middleware tiếp theo và vào Controller
            await _next(context);
        }
        catch (Exception ex)
        {
            // Ghi đầy đủ lỗi và Stack Trace vào log Server để lập trình viên dễ truy vết
            _logger.LogError(
                ex,
                "Lỗi không mong muốn tại {Method} {Path}. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);

            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // Nếu Server đã bắt đầu gửi dữ liệu về trình duyệt rồi thì không thể sửa Header/Body nữa
        if (context.Response.HasStarted)
        {
            return;
        }

        // Ánh xạ một số ngoại lệ phổ biến sang mã HTTP phù hợp
        var (statusCode, message) = exception switch
        {
            ArgumentException => (StatusCodes.Status400BadRequest, exception.Message),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Bạn không có quyền thực hiện thao tác này."),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Không tìm thấy tài nguyên yêu cầu."),
            _ => (StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.")
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        var responseBody = new
        {
            statusCode,
            message,
            traceId = context.TraceIdentifier,
            // Chỉ trả thêm chi tiết kỹ thuật khi đang phát triển (Development), ẩn đi ở Production
            detail = _environment.IsDevelopment() ? exception.Message : null
        };

        var json = JsonSerializer.Serialize(responseBody, JsonOptions);
        await context.Response.WriteAsync(json);
    }
}