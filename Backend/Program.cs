using SmartBudget.API.Middlewares;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartBudget.API.Data;
using SmartBudget.API.Models;
using SmartBudget.API.Repositories;
using SmartBudget.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Đọc chuỗi kết nối từ User Secrets và đăng ký AppDbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Không tìm thấy chuỗi kết nối 'DefaultConnection'. Hãy kiểm tra lại User Secrets.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// 1. Đăng ký các tầng Repository, Service và công cụ băm mật khẩu (Dependency Injection)
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

// 2. Cấu hình xác thực bằng JWT Bearer
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Không tìm thấy 'Jwt:Key'. Hãy kiểm tra lại User Secrets.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Không tìm thấy 'Jwt:Issuer' trong appsettings.json.");
var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Không tìm thấy 'Jwt:Audience' trong appsettings.json.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            // Mặc định .NET cho phép trễ 5 phút sau khi hết hạn; đặt về 0 để hết hạn chính xác
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// 3. Cấu hình CORS cho phép Frontend (Live Server / Live Preview) gọi API
const string frontendCorsPolicy = "SmartBudgetFrontend";
builder.Services.AddCors(options =>
{
    options.AddPolicy(frontendCorsPolicy, policy =>
    {
        policy.WithOrigins(
                "http://127.0.0.1:5500",
                "http://localhost:5500",
                "http://127.0.0.1:3000",
                "http://localhost:3000"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// 1. Lưới bắt lỗi toàn cục đặt đầu pipeline để bọc toàn bộ các lớp phía sau
app.UseMiddleware<GlobalExceptionMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // Giữ nguyên phần tài liệu OpenAPI/Swagger có sẵn trong file của anh
}

// 1. Chỉ ép chuyển sang HTTPS khi chạy thật (Production) để không làm gãy CORS Preflight lúc dev
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// 2. Kích hoạt CORS TRƯỚC Authentication và Authorization
app.UseCors(frontendCorsPolicy);

// 3. Xác thực danh tính (đọc JWT) trước, rồi mới kiểm tra quyền truy cập ([Authorize])
app.UseAuthentication();
app.UseAuthorization();

// 4. Định tuyến request vào các Controller
app.MapControllers();

app.Run();
