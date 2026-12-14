import { apiRequest, saveAuthSession, hasValidSession } from "./api.js";

// Nếu đã đăng nhập hợp lệ rồi thì đưa thẳng vào trang chính
if (hasValidSession()) {
  window.location.replace("./index.html");
}

const authAlert = document.getElementById("authAlert");
const loginForm = document.getElementById("loginForm");
const loginSubmitBtn = document.getElementById("loginSubmitBtn");
const registerForm = document.getElementById("registerForm");
const registerSubmitBtn = document.getElementById("registerSubmitBtn");

function showAlert(message, type = "danger") {
  authAlert.className = `alert alert-${type}`;
  // Dùng textContent thay vì innerHTML để chống lỗ hổng XSS
  authAlert.textContent = message;
}

function hideAlert() {
  authAlert.className = "alert d-none";
  authAlert.textContent = "";
}

function setButtonLoading(button, isLoading, defaultText, loadingText) {
  button.disabled = isLoading;
  button.textContent = isLoading ? loadingText : defaultText;
}

// Xóa thông báo cũ mỗi khi người dùng đổi qua lại giữa Tab Đăng nhập và Đăng ký
document
  .querySelectorAll('#authTabs button[data-bs-toggle="pill"]')
  .forEach((tab) => {
    tab.addEventListener("shown.bs.tab", hideAlert);
  });

// Xử lý Đăng nhập
loginForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  hideAlert();

  const email = document.getElementById("loginEmail").value.trim();
  const password = document.getElementById("loginPassword").value;

  if (!email || !password) {
    showAlert("Vui lòng nhập đầy đủ email và mật khẩu.");
    return;
  }

  setButtonLoading(loginSubmitBtn, true, "Đăng nhập", "Đang đăng nhập...");

  try {
    const data = await apiRequest("/api/auth/login", {
      method: "POST",
      body: { email, password },
      requiresAuth: false,
    });

    saveAuthSession(data);
    window.location.replace("./index.html");
  } catch (error) {
    showAlert(error.message);
  } finally {
    setButtonLoading(loginSubmitBtn, false, "Đăng nhập", "Đang đăng nhập...");
  }
});

// Xử lý Đăng ký
registerForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  hideAlert();

  const fullName = document.getElementById("registerFullName").value.trim();
  const email = document.getElementById("registerEmail").value.trim();
  const password = document.getElementById("registerPassword").value;
  const confirmPassword = document.getElementById(
    "registerConfirmPassword",
  ).value;

  if (!fullName || !email || !password) {
    showAlert("Vui lòng điền đầy đủ thông tin đăng ký.");
    return;
  }

  if (password.length < 6) {
    showAlert("Mật khẩu phải có ít nhất 6 ký tự.");
    return;
  }

  if (password !== confirmPassword) {
    showAlert("Mật khẩu nhập lại không khớp.");
    return;
  }

  setButtonLoading(
    registerSubmitBtn,
    true,
    "Tạo tài khoản",
    "Đang tạo tài khoản...",
  );

  try {
    const data = await apiRequest("/api/auth/register", {
      method: "POST",
      body: { fullName, email, password },
      requiresAuth: false,
    });

    saveAuthSession(data);
    window.location.replace("./index.html");
  } catch (error) {
    showAlert(error.message);
  } finally {
    setButtonLoading(
      registerSubmitBtn,
      false,
      "Tạo tài khoản",
      "Đang tạo tài khoản...",
    );
  }
});
