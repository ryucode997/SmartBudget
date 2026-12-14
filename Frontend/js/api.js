// Đổi số cổng 5123 thành đúng cổng HTTP hiển thị khi anh chạy `dotnet run`
export const API_BASE_URL = "http://localhost:5009";

const TOKEN_KEY = "smartbudget_token";
const EXPIRES_KEY = "smartbudget_expires_at";
const USER_KEY = "smartbudget_user";

// Lưu phiên đăng nhập sau khi Login / Register thành công
export function saveAuthSession(authData) {
  localStorage.setItem(TOKEN_KEY, authData.token);
  localStorage.setItem(EXPIRES_KEY, authData.expiresAt);
  localStorage.setItem(
    USER_KEY,
    JSON.stringify({
      userId: authData.userId,
      fullName: authData.fullName,
      email: authData.email,
    }),
  );
}

export function getToken() {
  return localStorage.getItem(TOKEN_KEY);
}

export function getStoredUser() {
  const raw = localStorage.getItem(USER_KEY);
  if (!raw) return null;

  try {
    return JSON.parse(raw);
  } catch {
    return null;
  }
}

export function clearAuthSession() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(EXPIRES_KEY);
  localStorage.removeItem(USER_KEY);
}

// Kiểm tra xem có thẻ JWT và thẻ còn hạn sử dụng hay không
export function hasValidSession() {
  const token = getToken();
  const expiresAt = localStorage.getItem(EXPIRES_KEY);
  if (!token || !expiresAt) return false;

  const expireTime = Date.parse(expiresAt);
  if (Number.isNaN(expireTime) || Date.now() >= expireTime) {
    clearAuthSession();
    return false;
  }

  return true;
}

// Trích xuất thông báo lỗi dễ đọc từ cả { message } lẫn Validation { errors } của ASP.NET Core
function extractErrorMessage(data, fallbackMessage) {
  if (!data) return fallbackMessage;

  if (typeof data.message === "string" && data.message.trim()) {
    return data.message;
  }

  if (data.errors && typeof data.errors === "object") {
    const messages = Object.values(data.errors).flat();
    if (messages.length > 0) {
      return messages.join(" ");
    }
  }

  return fallbackMessage;
}

// Hàm gọi API chuẩn dùng chung cho toàn bộ dự án SmartBudget
export async function apiRequest(endpoint, options = {}) {
  const { method = "GET", body = null, requiresAuth = true } = options;

  const headers = {};

  if (body !== null) {
    headers["Content-Type"] = "application/json";
  }

  if (requiresAuth) {
    const token = getToken();
    if (token) {
      headers["Authorization"] = `Bearer ${token}`;
    }
  }

  let response;
  try {
    response = await fetch(`${API_BASE_URL}${endpoint}`, {
      method,
      headers,
      body: body !== null ? JSON.stringify(body) : undefined,
    });
  } catch {
    throw new Error(
      "Không thể kết nối tới máy chủ API. Hãy kiểm tra Backend đã chạy chưa.",
    );
  }

  // Mã 204 No Content (như khi xóa thành công) không có phần thân JSON
  if (response.status === 204) {
    return null;
  }

  let data = null;
  const contentType = response.headers.get("content-type") || "";
  if (contentType.includes("application/json")) {
    data = await response.json();
  }

  if (!response.ok) {
    if (response.status === 401 && requiresAuth) {
      clearAuthSession();
    }

    const error = new Error(
      extractErrorMessage(
        data,
        `Yêu cầu thất bại (mã lỗi ${response.status}).`,
      ),
    );
    error.status = response.status;
    throw error;
  }

  return data;
}
