# SmartBudget — Ứng dụng Quản lý Thu Chi Cá Nhân (Full-Stack)

**SmartBudget** là ứng dụng web Full-stack giúp người dùng quản lý tài chính cá nhân: phân loại danh mục thu/chi, ghi chép giao dịch hằng ngày, lọc dữ liệu đa điều kiện và theo dõi dòng tiền trực quan qua biểu đồ.

Dự án được xây dựng theo mô hình tách biệt **Frontend – Backend** với kiến trúc phân lớp chuẩn **4 tầng** ở Backend và chú trọng bảo mật ngay từ tầng thiết kế.

---

## Tính năng chính

*   **Xác thực & Phân quyền (Authentication & Authorization):** Đăng ký, đăng nhập, bảo vệ toàn bộ API nghiệp vụ bằng **JWT Bearer**, băm mật khẩu 1 chiều bằng `IPasswordHasher<User>` (PBKDF2 + Salt ngẫu nhiên).
*   **Quản lý Danh mục (Categories CRUD):** Tạo, sửa, xóa, lọc theo loại (`Income` / `Expense`); chặn trùng tên và chặn xóa/đổi loại khi danh mục đã phát sinh giao dịch.
*   **Quản lý Giao dịch (Transactions CRUD):** Ghi chép thu/chi, lọc theo khoảng ngày (`fromDate` – `toDate`), loại giao dịch, danh mục và tìm kiếm theo từ khóa có **Debounce 350ms**.
*   **Dashboard & Biểu đồ đồng bộ:** Thống kê Tổng thu, Tổng chi, Số dư hiện tại và vẽ biểu đồ tròn **Chart.js (Doughnut)** tự động cập nhật ngay khi dữ liệu thay đổi.
*   **Xử lý lỗi tập trung:** `GlobalExceptionMiddleware` ghi log kèm `TraceId` trên Server và trả JSON đồng nhất về Frontend, ẩn chi tiết nội bộ ngoài môi trường Development.

---

## Công nghệ sử dụng (Tech Stack)

| Tầng hệ thống | Công nghệ |
| :--- | :--- |
| **Backend** | C#, ASP.NET Core Web API, Entity Framework Core (Code-First Migrations) |
| **Database** | Microsoft SQL Server (`SmartBudgetDb`) |
| **Bảo mật** | JWT Bearer Authentication, `IPasswordHasher<User>`, .NET User Secrets, CORS Policy |
| **Frontend** | HTML5, CSS3, Bootstrap 5, JavaScript (ES6 Modules), Chart.js v4 |

---

## Kiến trúc hệ thống & Cấu trúc thư mục

Backend áp dụng **Layered Architecture** gồm 4 tầng rõ ràng: `Controller -> Service -> Repository -> EF Core / SQL Server`, kết hợp DTO để tránh lộ dữ liệu nhạy cảm và tách biệt Model lưu trữ.

```text
SmartBudget/
├── Backend/                        # ASP.NET Core Web API
│   ├── Controllers/                # AuthController, CategoriesController, TransactionsController
│   ├── Services/                   # Logic nghiệp vụ & Interface (DI)
│   ├── Repositories/               # Truy vấn EF Core & SQL Server
│   ├── Models/                     # Thực thể: User, Category, Transaction
│   ├── DTOs/                       # Request / Response DTOs có Data Annotations Validation
│   ├── Data/                       # AppDbContext & Fluent API configuration
│   ├── Middlewares/                # GlobalExceptionMiddleware
│   ├── Migrations/                 # Lịch sử EF Core Migrations
│   └── Program.cs                  # Cấu hình DI, CORS, JWT, Middleware Pipeline
│
└── Frontend/                       # Giao diện Client tách biệt
    ├── css/style.css               # Tùy chỉnh giao diện trên nền Bootstrap 5
    ├── js/
    │   ├── api.js                  # Wrapper gọi Fetch API, tự động đính kèm JWT & xử lý lỗi
    │   ├── auth.js                 # Xử lý Đăng nhập / Đăng ký
    │   ├── dashboard.js            # Thẻ thống kê, Chart.js & CRUD Danh mục
    │   └── transactions.js         # Bảng giao dịch, bộ lọc đa điều kiện & tìm kiếm Debounce
    ├── login.html                  # Trang Đăng nhập / Đăng ký
    └── index.html                  # Trang Dashboard chính
```

---

## Thiết kế Cơ sở dữ liệu (Database Schema)

Gồm 3 bảng liên kết quan hệ **1 - Nhiều** với quy tắc toàn vẹn cấu hình qua Fluent API:

*   **`Users` (1) — (Nhiều) `Categories` & `Transactions`:** Cột `Email` đặt chỉ mục `UNIQUE`, chỉ lưu `PasswordHash`.
*   **`Categories` (1) — (Nhiều) `Transactions`:** Ràng buộc `CHECK ([Type] IN ('Income', 'Expense'))`.
*   **`Transactions`:** Kiểu tiền tệ `DECIMAL(18, 2)`, ràng buộc `CHECK ([Amount] > 0)`.
*   Toàn bộ khóa ngoại dùng `DeleteBehavior.Restrict` để bảo vệ dữ liệu tài chính và tránh xung đột cascade trên SQL Server.

---

## Danh sách API chính

| Nhóm | Method | Endpoint | Mô tả |
| :--- | :--- | :--- | :--- |
| **Auth** | `POST` | `/api/auth/register` | Đăng ký tài khoản mới và nhận JWT |
| **Auth** | `POST` | `/api/auth/login` | Đăng nhập và nhận JWT |
| **Auth** | `GET` | `/api/auth/me` | Lấy thông tin người dùng hiện tại (`[Authorize]`) |
| **Categories** | `GET / POST` | `/api/categories` | Lấy danh sách (hỗ trợ `?type=`) / Tạo danh mục |
| **Categories** | `GET / PUT / DELETE` | `/api/categories/{id}` | Xem chi tiết / Cập nhật / Xóa danh mục |
| **Transactions** | `GET / POST` | `/api/transactions` | Lọc theo ngày, loại, danh mục, từ khóa / Tạo giao dịch |
| **Transactions** | `GET` | `/api/transactions/summary` | Thống kê Tổng thu, Tổng chi, Số dư & phân bổ danh mục |
| **Transactions** | `GET / PUT / DELETE` | `/api/transactions/{id}` | Xem chi tiết / Cập nhật / Xóa giao dịch |

---

## Điểm nhấn Bảo mật

*   **Chống SQL Injection:** Sử dụng truy vấn tham số hóa qua Entity Framework Core.
*   **Chống IDOR (truy cập chéo dữ liệu):** Lấy `UserId` trực tiếp từ JWT Claims ở Backend; kiểm tra sở hữu kép (`Id` và `UserId`) kể cả khi gán `CategoryId` cho giao dịch; trả `404` để hạn chế dò ID tài nguyên.
*   **Chống XSS ở Frontend:** Hiển thị toàn bộ dữ liệu người dùng bằng `document.createElement` và `textContent`, không dùng `innerHTML`.
*   **Tách biệt thông tin bí mật:** Chuỗi kết nối SQL Server và `Jwt:Key` được lưu bằng **.NET User Secrets**, không đưa vào mã nguồn.

---

## Hướng dẫn cài đặt & chạy cục bộ (Windows)

### Yêu cầu môi trường
*   .NET SDK (8.0 trở lên)
*   Microsoft SQL Server & SSMS
*   VS Code (cài sẵn extension **Live Server**)

### 1. Clone dự án
```powershell
git clone [https://github.com/](https://github.com/ryucode997/SmartBudget.git
cd SmartBudget\Backend
```

### 2. Cấu hình User Secrets (Database & JWT Key)
```powershell
# Khởi tạo User Secrets nếu chưa có
dotnet user-secrets init

# Thiết lập chuỗi kết nối SQL Server (đổi Server nếu dùng .\SQLEXPRESS hoặc LocalDB)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=SmartBudgetDb;Trusted_Connection=True;TrustServerCertificate=True;"

# Sinh khóa bí mật JWT ngẫu nhiên 256-bit
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($bytes))
```

### 3. Tạo Database và chạy Backend
```powershell
dotnet ef database update
dotnet run
```
Ghi chú lại địa chỉ HTTP hiển thị ở dòng `Now listening on:` (ví dụ `http://localhost:5009`).

### 4. Chạy Frontend
1. Mở file `Frontend/js/api.js` và đảm bảo biến `API_BASE_URL` khớp với địa chỉ HTTP của Backend.
2. Mở `Frontend/login.html` bằng **VS Code Live Server** (mặc định `http://127.0.0.1:5500`) hoặc chạy `python -m http.server 5500` trong thư mục `Frontend`.

---

## Ảnh chụp màn hình (Screenshots)

*(Mẹo: Chụp 2 tấm ảnh màn hình trang Đăng nhập và trang Dashboard có biểu đồ Chart.js, lưu vào thư mục `Frontend/assets/` rồi chèn vào đây bằng cú pháp `![Dashboard](./Frontend/assets/dashboard.png)` để trang GitHub bắt mắt hơn nhiều nha!)*
