import { apiRequest, hasValidSession, clearAuthSession } from "./api.js";
import {
  initTransactions,
  refreshTransactionCategories,
  loadTransactions,
} from "./transactions.js";

// 1. Bảo vệ trang: chưa có phiên JWT hợp lệ thì đưa ngay về trang Đăng nhập
if (!hasValidSession()) {
  window.location.replace("./login.html");
}

// 2. Các phần tử DOM cần tương tác
const navUserName = document.getElementById("navUserName");
const logoutBtn = document.getElementById("logoutBtn");
const dashboardAlert = document.getElementById("dashboardAlert");

const summaryFilterForm = document.getElementById("summaryFilterForm");
const summaryFromDate = document.getElementById("summaryFromDate");
const summaryToDate = document.getElementById("summaryToDate");
const resetSummaryFilterBtn = document.getElementById("resetSummaryFilterBtn");

const totalIncomeValue = document.getElementById("totalIncomeValue");
const totalExpenseValue = document.getElementById("totalExpenseValue");
const balanceValue = document.getElementById("balanceValue");
const transactionCountValue = document.getElementById("transactionCountValue");

const chartTypeSelect = document.getElementById("chartTypeSelect");
const chartWrapper = document.getElementById("chartWrapper");
const chartEmptyState = document.getElementById("chartEmptyState");
const breakdownChartCanvas = document.getElementById("breakdownChartCanvas");

const categoryFilterType = document.getElementById("categoryFilterType");
const openAddCategoryBtn = document.getElementById("openAddCategoryBtn");
const categoryList = document.getElementById("categoryList");
const categoryEmptyState = document.getElementById("categoryEmptyState");

const categoryModalEl = document.getElementById("categoryModal");
const categoryModal = new window.bootstrap.Modal(categoryModalEl);
const categoryModalTitle = document.getElementById("categoryModalTitle");
const categoryModalAlert = document.getElementById("categoryModalAlert");
const categoryForm = document.getElementById("categoryForm");
const categoryIdInput = document.getElementById("categoryIdInput");
const categoryNameInput = document.getElementById("categoryNameInput");
const categoryTypeInput = document.getElementById("categoryTypeInput");
const saveCategoryBtn = document.getElementById("saveCategoryBtn");

// 3. Trạng thái (State) dùng trong trang
let breakdownChartInstance = null;
let currentSummary = null;

// Bộ định dạng tiền tệ Việt Nam chuẩn (VD: 15.000.000 ₫)
const vndFormatter = new Intl.NumberFormat("vi-VN", {
  style: "currency",
  currency: "VND",
});

const CHART_PALETTE = [
  "#14213d",
  "#2a9d8f",
  "#e76f51",
  "#e9c46a",
  "#457b9d",
  "#8d99ae",
  "#f4a261",
  "#264653",
];

function formatCurrency(amount) {
  return vndFormatter.format(Number(amount) || 0);
}

function showDashboardAlert(message, type = "danger") {
  dashboardAlert.className = `alert alert-${type}`;
  dashboardAlert.textContent = message;
}

function hideDashboardAlert() {
  dashboardAlert.className = "alert d-none";
  dashboardAlert.textContent = "";
}

function showModalAlert(message) {
  categoryModalAlert.classList.remove("d-none");
  categoryModalAlert.textContent = message;
}

function hideModalAlert() {
  categoryModalAlert.classList.add("d-none");
  categoryModalAlert.textContent = "";
}

function handleApiError(error, target = "dashboard") {
  if (error.status === 401) {
    clearAuthSession();
    window.location.replace("./login.html");
    return;
  }

  if (target === "modal") {
    showModalAlert(error.message);
  } else {
    showDashboardAlert(error.message, "danger");
  }
}

// ===== PHẦN A: THÔNG TIN USER & ĐĂNG XUẤT =====
logoutBtn.addEventListener("click", () => {
  clearAuthSession();
  window.location.replace("./login.html");
});

async function loadCurrentUser() {
  const user = await apiRequest("/api/auth/me");
  navUserName.textContent = `Xin chào, ${user.fullName}`;
}

// ===== PHẦN B: THẺ THỐNG KÊ & BIỂU ĐỒ CHART.JS =====
async function loadSummary() {
  const fromDate = summaryFromDate.value;
  const toDate = summaryToDate.value;

  if (fromDate && toDate && fromDate > toDate) {
    showDashboardAlert(
      "Ngày bắt đầu không được lớn hơn ngày kết thúc.",
      "warning",
    );
    return;
  }

  hideDashboardAlert();

  const params = new URLSearchParams();
  if (fromDate) params.set("fromDate", fromDate);
  if (toDate) params.set("toDate", toDate);

  const queryString = params.toString();
  const endpoint = queryString
    ? `/api/transactions/summary?${queryString}`
    : "/api/transactions/summary";

  currentSummary = await apiRequest(endpoint);
  renderSummaryCards(currentSummary);
  renderBreakdownChart(currentSummary);
}

function renderSummaryCards(summary) {
  totalIncomeValue.textContent = formatCurrency(summary.totalIncome);
  totalExpenseValue.textContent = formatCurrency(summary.totalExpense);
  balanceValue.textContent = formatCurrency(summary.balance);
  transactionCountValue.textContent = `${summary.transactionCount} giao dịch`;

  // Đổi màu số dư sang đỏ nếu bị âm
  balanceValue.classList.toggle("text-danger", summary.balance < 0);
}

function renderBreakdownChart(summary) {
  const selectedType = chartTypeSelect.value;
  const items = (summary?.categoryBreakdown || []).filter(
    (item) => item.categoryType === selectedType,
  );

  // Luôn hủy biểu đồ cũ trước khi vẽ lại để tránh lỗi chồng Canvas
  if (breakdownChartInstance) {
    breakdownChartInstance.destroy();
    breakdownChartInstance = null;
  }

  if (items.length === 0) {
    chartWrapper.classList.add("d-none");
    chartEmptyState.classList.remove("d-none");
    return;
  }

  chartWrapper.classList.remove("d-none");
  chartEmptyState.classList.add("d-none");

  const labels = items.map((item) => item.categoryName);
  const values = items.map((item) => item.totalAmount);
  const colors = items.map(
    (_, index) => CHART_PALETTE[index % CHART_PALETTE.length],
  );

  breakdownChartInstance = new window.Chart(breakdownChartCanvas, {
    type: "doughnut",
    data: {
      labels,
      datasets: [
        {
          data: values,
          backgroundColor: colors,
          borderWidth: 2,
          borderColor: "#ffffff",
        },
      ],
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      cutout: "62%",
      plugins: {
        legend: {
          position: "bottom",
          labels: {
            padding: 16,
            usePointStyle: true,
          },
        },
        tooltip: {
          callbacks: {
            label: (context) => {
              const amount = context.parsed;
              const total = values.reduce((sum, val) => sum + val, 0);
              const percent =
                total > 0 ? ((amount / total) * 100).toFixed(1) : 0;
              return ` ${context.label}: ${formatCurrency(amount)} (${percent}%)`;
            },
          },
        },
      },
    },
  });
}

summaryFilterForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  try {
    await loadSummary();
  } catch (error) {
    handleApiError(error);
  }
});

resetSummaryFilterBtn.addEventListener("click", async () => {
  summaryFromDate.value = "";
  summaryToDate.value = "";
  try {
    await loadSummary();
  } catch (error) {
    handleApiError(error);
  }
});

chartTypeSelect.addEventListener("change", () => {
  if (currentSummary) {
    renderBreakdownChart(currentSummary);
  }
});

// ===== PHẦN C: QUẢN LÝ DANH MỤC (CATEGORIES CRUD) =====
async function loadCategories() {
  const selectedType = categoryFilterType.value;
  const endpoint = selectedType
    ? `/api/categories?type=${encodeURIComponent(selectedType)}`
    : "/api/categories";

  const categories = await apiRequest(endpoint);
  renderCategories(categories);
}

function renderCategories(categories) {
  categoryList.replaceChildren();

  if (!categories || categories.length === 0) {
    categoryEmptyState.classList.remove("d-none");
    return;
  }

  categoryEmptyState.classList.add("d-none");

  categories.forEach((category) => {
    const row = document.createElement("div");
    row.className =
      "category-item d-flex justify-content-between align-items-center border px-3 py-2";

    // Bên trái: Tên danh mục + Nhãn loại (Thu / Chi)
    const infoGroup = document.createElement("div");
    infoGroup.className = "d-flex align-items-center gap-2 flex-wrap";

    const badge = document.createElement("span");
    const isIncome = category.type === "Income";
    badge.className = isIncome
      ? "badge text-bg-success-subtle text-success border border-success-subtle"
      : "badge text-bg-danger-subtle text-danger border border-danger-subtle";
    badge.textContent = isIncome ? "Thu nhập" : "Chi tiêu";

    const nameSpan = document.createElement("span");
    nameSpan.className = "fw-medium";
    nameSpan.textContent = category.name;

    infoGroup.append(badge, nameSpan);

    // Bên phải: Nút Sửa và Xóa
    const actionGroup = document.createElement("div");
    actionGroup.className = "d-flex gap-1";

    const editBtn = document.createElement("button");
    editBtn.type = "button";
    editBtn.className = "btn btn-outline-secondary btn-sm";
    editBtn.textContent = "Sửa";
    editBtn.addEventListener("click", () => openEditCategoryModal(category));

    const deleteBtn = document.createElement("button");
    deleteBtn.type = "button";
    deleteBtn.className = "btn btn-outline-danger btn-sm";
    deleteBtn.textContent = "Xóa";
    deleteBtn.addEventListener("click", () => handleDeleteCategory(category));

    actionGroup.append(editBtn, deleteBtn);
    row.append(infoGroup, actionGroup);
    categoryList.appendChild(row);
  });
}

function openCreateCategoryModal() {
  hideModalAlert();
  categoryForm.reset();
  categoryIdInput.value = "";
  categoryModalTitle.textContent = "Thêm danh mục mới";
  saveCategoryBtn.textContent = "Tạo danh mục";
  categoryModal.show();
}

function openEditCategoryModal(category) {
  hideModalAlert();
  categoryIdInput.value = category.id;
  categoryNameInput.value = category.name;
  categoryTypeInput.value = category.type;
  categoryModalTitle.textContent = "Chỉnh sửa danh mục";
  saveCategoryBtn.textContent = "Lưu thay đổi";
  categoryModal.show();
}

openAddCategoryBtn.addEventListener("click", openCreateCategoryModal);

categoryFilterType.addEventListener("change", async () => {
  try {
    await loadCategories();
  } catch (error) {
    handleApiError(error);
  }
});

categoryForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  hideModalAlert();

  const id = categoryIdInput.value;
  const name = categoryNameInput.value.trim();
  const type = categoryTypeInput.value;

  if (!name) {
    showModalAlert("Vui lòng nhập tên danh mục.");
    return;
  }

  const isEditMode = Boolean(id);
  const defaultLabel = isEditMode ? "Lưu thay đổi" : "Tạo danh mục";
  saveCategoryBtn.disabled = true;
  saveCategoryBtn.textContent = "Đang lưu...";

  try {
    if (isEditMode) {
      await apiRequest(`/api/categories/${id}`, {
        method: "PUT",
        body: { name, type },
      });
    } else {
      await apiRequest("/api/categories", {
        method: "POST",
        body: { name, type },
      });
    }

    categoryModal.hide();
    showDashboardAlert(
      isEditMode
        ? "Cập nhật danh mục thành công."
        : "Tạo danh mục mới thành công.",
      "success",
    );

    // Tải lại Danh mục, Thống kê, Dropdown danh mục của Giao dịch và Bảng Giao dịch
    await Promise.all([
      loadCategories(),
      loadSummary(),
      refreshTransactionCategories(),
      loadTransactions(),
    ]);
  } catch (error) {
    handleApiError(error, "modal");
  } finally {
    saveCategoryBtn.disabled = false;
    saveCategoryBtn.textContent = defaultLabel;
  }
});

async function handleDeleteCategory(category) {
  const confirmed = window.confirm(
    `Bạn có chắc muốn xóa danh mục "${category.name}" không?`,
  );
  if (!confirmed) return;

  hideDashboardAlert();

  try {
    await apiRequest(`/api/categories/${category.id}`, {
      method: "DELETE",
    });

    showDashboardAlert(`Đã xóa danh mục "${category.name}".`, "success");
    await Promise.all([
      loadCategories(),
      loadSummary(),
      refreshTransactionCategories(),
    ]);
  } catch (error) {
    handleApiError(error);
  }
}

// ===== KHỞI TẠO DASHBOARD KHI MỞ TRANG =====
async function initDashboard() {
  initTransactions({
    onDataChanged: loadSummary,
    onError: (error) => handleApiError(error, "dashboard"),
    onNotify: showDashboardAlert,
  });

  try {
    await Promise.all([
      loadCurrentUser(),
      loadSummary(),
      loadCategories(),
      refreshTransactionCategories(),
      loadTransactions(),
    ]);
  } catch (error) {
    handleApiError(error);
  }
}

initDashboard();
