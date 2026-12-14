import { apiRequest } from "./api.js";

// Các phần tử DOM của khu vực Giao dịch
const txFilterForm = document.getElementById("txFilterForm");
const txFromDate = document.getElementById("txFromDate");
const txToDate = document.getElementById("txToDate");
const txTypeFilter = document.getElementById("txTypeFilter");
const txCategoryFilter = document.getElementById("txCategoryFilter");
const txSearchInput = document.getElementById("txSearchInput");
const resetTxFilterBtn = document.getElementById("resetTxFilterBtn");
const openAddTxBtn = document.getElementById("openAddTxBtn");

const txTableBody = document.getElementById("txTableBody");
const txEmptyState = document.getElementById("txEmptyState");
const txResultCount = document.getElementById("txResultCount");

const transactionModalEl = document.getElementById("transactionModal");
const transactionModal = new window.bootstrap.Modal(transactionModalEl);
const transactionModalTitle = document.getElementById("transactionModalTitle");
const transactionModalAlert = document.getElementById("transactionModalAlert");
const transactionForm = document.getElementById("transactionForm");
const txIdInput = document.getElementById("txIdInput");
const txCategoryInput = document.getElementById("txCategoryInput");
const txAmountInput = document.getElementById("txAmountInput");
const txDateInput = document.getElementById("txDateInput");
const txNoteInput = document.getElementById("txNoteInput");
const saveTxBtn = document.getElementById("saveTxBtn");

// Trạng thái nội bộ của module Transactions
let allUserCategories = [];
let searchDebounceTimer = null;
let callbacks = {
  onDataChanged: async () => {},
  onError: () => {},
  onNotify: () => {},
};

const vndFormatter = new Intl.NumberFormat("vi-VN", {
  style: "currency",
  currency: "VND",
});

const dateTimeFormatter = new Intl.DateTimeFormat("vi-VN", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit",
});

function formatCurrency(amount) {
  return vndFormatter.format(Number(amount) || 0);
}

function formatDisplayDateTime(isoString) {
  const parsed = new Date(isoString);
  if (Number.isNaN(parsed.getTime())) return isoString;
  return dateTimeFormatter.format(parsed);
}

// Chuyển Date hoặc chuỗi ISO thành định dạng "YYYY-MM-DDTHH:mm" cho ô <input type="datetime-local">
function toDateTimeLocalValue(dateInput) {
  const d = dateInput instanceof Date ? dateInput : new Date(dateInput);
  if (Number.isNaN(d.getTime())) return "";

  const pad = (n) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

function showTxModalAlert(message) {
  transactionModalAlert.classList.remove("d-none");
  transactionModalAlert.textContent = message;
}

function hideTxModalAlert() {
  transactionModalAlert.classList.add("d-none");
  transactionModalAlert.textContent = "";
}

// Tải toàn bộ danh mục của user để đổ vào bộ lọc & Modal Thêm/Sửa giao dịch
export async function refreshTransactionCategories() {
  allUserCategories = await apiRequest("/api/categories");
  populateCategoryDropdowns(allUserCategories);
}

function populateCategoryDropdowns(categories) {
  // 1. Đổ vào dropdown Bộ lọc danh mục
  const previousFilterValue = txCategoryFilter.value;
  txCategoryFilter.replaceChildren();

  const defaultOpt = document.createElement("option");
  defaultOpt.value = "";
  defaultOpt.textContent = "Tất cả danh mục";
  txCategoryFilter.appendChild(defaultOpt);

  categories.forEach((cat) => {
    const opt = document.createElement("option");
    opt.value = String(cat.id);
    opt.textContent = `${cat.name} (${cat.type === "Income" ? "Thu" : "Chi"})`;
    txCategoryFilter.appendChild(opt);
  });

  if (
    [...txCategoryFilter.options].some((o) => o.value === previousFilterValue)
  ) {
    txCategoryFilter.value = previousFilterValue;
  }

  // 2. Đổ vào dropdown trong Modal Thêm/Sửa giao dịch (chia 2 nhóm Thu / Chi bằng <optgroup>)
  txCategoryInput.replaceChildren();

  const expenseCats = categories.filter((c) => c.type === "Expense");
  const incomeCats = categories.filter((c) => c.type === "Income");

  if (expenseCats.length > 0) {
    const expenseGroup = document.createElement("optgroup");
    expenseGroup.label = "Chi tiêu (Expense)";
    expenseCats.forEach((cat) => {
      const opt = document.createElement("option");
      opt.value = String(cat.id);
      opt.textContent = cat.name;
      expenseGroup.appendChild(opt);
    });
    txCategoryInput.appendChild(expenseGroup);
  }

  if (incomeCats.length > 0) {
    const incomeGroup = document.createElement("optgroup");
    incomeGroup.label = "Thu nhập (Income)";
    incomeCats.forEach((cat) => {
      const opt = document.createElement("option");
      opt.value = String(cat.id);
      opt.textContent = cat.name;
      incomeGroup.appendChild(opt);
    });
    txCategoryInput.appendChild(incomeGroup);
  }
}

// Gọi GET /api/transactions kèm các tham số đang lọc
export async function loadTransactions() {
  const fromDate = txFromDate.value;
  const toDate = txToDate.value;

  if (fromDate && toDate && fromDate > toDate) {
    callbacks.onNotify(
      "Ngày bắt đầu không được lớn hơn ngày kết thúc.",
      "warning",
    );
    return;
  }

  const params = new URLSearchParams();
  if (fromDate) params.set("fromDate", fromDate);
  if (toDate) params.set("toDate", toDate);
  if (txTypeFilter.value) params.set("type", txTypeFilter.value);
  if (txCategoryFilter.value) params.set("categoryId", txCategoryFilter.value);

  const keyword = txSearchInput.value.trim();
  if (keyword) params.set("search", keyword);

  const queryString = params.toString();
  const endpoint = queryString
    ? `/api/transactions?${queryString}`
    : "/api/transactions";

  const transactions = await apiRequest(endpoint);
  renderTransactionsTable(transactions);
}

function renderTransactionsTable(transactions) {
  txTableBody.replaceChildren();
  const count = transactions ? transactions.length : 0;
  txResultCount.textContent = `${count} kết quả`;

  if (count === 0) {
    txEmptyState.classList.remove("d-none");
    return;
  }

  txEmptyState.classList.add("d-none");

  transactions.forEach((tx) => {
    const tr = document.createElement("tr");
    const isIncome = tx.categoryType === "Income";

    // Cột 1: Ngày giờ giao dịch
    const dateTd = document.createElement("td");
    dateTd.className = "text-nowrap small text-muted";
    dateTd.textContent = formatDisplayDateTime(tx.transactionDate);

    // Cột 2: Danh mục kèm nhãn Thu / Chi
    const categoryTd = document.createElement("td");
    const badge = document.createElement("span");
    badge.className = isIncome
      ? "badge text-bg-success-subtle text-success border border-success-subtle me-2"
      : "badge text-bg-danger-subtle text-danger border border-danger-subtle me-2";
    badge.textContent = isIncome ? "Thu" : "Chi";

    const catNameSpan = document.createElement("span");
    catNameSpan.className = "fw-medium";
    catNameSpan.textContent = tx.categoryName;

    categoryTd.append(badge, catNameSpan);

    // Cột 3: Ghi chú
    const noteTd = document.createElement("td");
    noteTd.className = "text-muted small";
    noteTd.textContent = tx.note || "—";

    // Cột 4: Số tiền (+ xanh cho Thu, - đỏ cho Chi)
    const amountTd = document.createElement("td");
    amountTd.className = `text-end fw-bold text-nowrap ${isIncome ? "text-success" : "text-danger"}`;
    amountTd.textContent = `${isIncome ? "+" : "-"}${formatCurrency(tx.amount)}`;

    // Cột 5: Nút Sửa / Xóa
    const actionTd = document.createElement("td");
    actionTd.className = "text-end text-nowrap";

    const editBtn = document.createElement("button");
    editBtn.type = "button";
    editBtn.className = "btn btn-outline-secondary btn-sm me-1";
    editBtn.textContent = "Sửa";
    editBtn.addEventListener("click", () => openEditTransactionModal(tx));

    const deleteBtn = document.createElement("button");
    deleteBtn.type = "button";
    deleteBtn.className = "btn btn-outline-danger btn-sm";
    deleteBtn.textContent = "Xóa";
    deleteBtn.addEventListener("click", () => handleDeleteTransaction(tx));

    actionTd.append(editBtn, deleteBtn);

    tr.append(dateTd, categoryTd, noteTd, amountTd, actionTd);
    txTableBody.appendChild(tr);
  });
}

function openCreateTransactionModal() {
  if (allUserCategories.length === 0) {
    callbacks.onNotify(
      "Bạn cần tạo ít nhất 1 danh mục trước khi thêm giao dịch.",
      "warning",
    );
    return;
  }

  hideTxModalAlert();
  transactionForm.reset();
  txIdInput.value = "";
  txDateInput.value = toDateTimeLocalValue(new Date());
  transactionModalTitle.textContent = "Thêm giao dịch mới";
  saveTxBtn.textContent = "Lưu giao dịch";
  transactionModal.show();
}

function openEditTransactionModal(tx) {
  hideTxModalAlert();
  txIdInput.value = String(tx.id);
  txCategoryInput.value = String(tx.categoryId);
  txAmountInput.value = String(tx.amount);
  txDateInput.value = toDateTimeLocalValue(tx.transactionDate);
  txNoteInput.value = tx.note || "";
  transactionModalTitle.textContent = "Chỉnh sửa giao dịch";
  saveTxBtn.textContent = "Lưu thay đổi";
  transactionModal.show();
}

async function handleDeleteTransaction(tx) {
  const confirmed = window.confirm(
    `Bạn có chắc muốn xóa giao dịch "${tx.categoryName}" (${formatCurrency(tx.amount)}) không?`,
  );
  if (!confirmed) return;

  try {
    await apiRequest(`/api/transactions/${tx.id}`, {
      method: "DELETE",
    });

    callbacks.onNotify("Đã xóa giao dịch.", "success");
    await Promise.all([loadTransactions(), callbacks.onDataChanged()]);
  } catch (error) {
    callbacks.onError(error);
  }
}

// Khởi tạo toàn bộ sự kiện cho khu vực Giao dịch
export function initTransactions(options) {
  callbacks = { ...callbacks, ...options };

  openAddTxBtn.addEventListener("click", openCreateTransactionModal);

  txFilterForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    try {
      await loadTransactions();
    } catch (error) {
      callbacks.onError(error);
    }
  });

  // Tự động lọc ngay khi đổi Loại hoặc Danh mục
  txTypeFilter.addEventListener("change", async () => {
    try {
      await loadTransactions();
    } catch (error) {
      callbacks.onError(error);
    }
  });

  txCategoryFilter.addEventListener("change", async () => {
    try {
      await loadTransactions();
    } catch (error) {
      callbacks.onError(error);
    }
  });

  // Debounce 350ms khi gõ từ khóa tìm kiếm
  txSearchInput.addEventListener("input", () => {
    clearTimeout(searchDebounceTimer);
    searchDebounceTimer = setTimeout(async () => {
      try {
        await loadTransactions();
      } catch (error) {
        callbacks.onError(error);
      }
    }, 350);
  });

  resetTxFilterBtn.addEventListener("click", async () => {
    txFromDate.value = "";
    txToDate.value = "";
    txTypeFilter.value = "";
    txCategoryFilter.value = "";
    txSearchInput.value = "";
    try {
      await loadTransactions();
    } catch (error) {
      callbacks.onError(error);
    }
  });

  // Xử lý Submit Form Thêm mới / Chỉnh sửa Giao dịch
  transactionForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    hideTxModalAlert();

    const id = txIdInput.value;
    const categoryId = Number(txCategoryInput.value);
    const amount = Number(txAmountInput.value);
    const rawDate = txDateInput.value;
    const note = txNoteInput.value.trim();

    if (!categoryId) {
      showTxModalAlert("Vui lòng chọn danh mục.");
      return;
    }

    if (!Number.isFinite(amount) || amount <= 0) {
      showTxModalAlert("Số tiền phải lớn hơn 0.");
      return;
    }

    if (!rawDate) {
      showTxModalAlert("Vui lòng chọn ngày giờ giao dịch.");
      return;
    }

    // Bổ sung ":00" để tạo chuỗi ISO local chuẩn (VD: "2026-12-14T15:30:00")
    const transactionDate = rawDate.length === 16 ? `${rawDate}:00` : rawDate;

    const payload = {
      categoryId,
      amount,
      transactionDate,
      note: note || null,
    };

    const isEditMode = Boolean(id);
    const defaultLabel = isEditMode ? "Lưu thay đổi" : "Lưu giao dịch";
    saveTxBtn.disabled = true;
    saveTxBtn.textContent = "Đang lưu...";

    try {
      if (isEditMode) {
        await apiRequest(`/api/transactions/${id}`, {
          method: "PUT",
          body: payload,
        });
      } else {
        await apiRequest("/api/transactions", {
          method: "POST",
          body: payload,
        });
      }

      transactionModal.hide();
      callbacks.onNotify(
        isEditMode
          ? "Cập nhật giao dịch thành công."
          : "Thêm giao dịch mới thành công.",
        "success",
      );

      // Tải lại cả Bảng giao dịch lẫn Thống kê + Biểu đồ đồng bộ
      await Promise.all([loadTransactions(), callbacks.onDataChanged()]);
    } catch (error) {
      if (error.status === 401) {
        transactionModal.hide();
        callbacks.onError(error);
      } else {
        showTxModalAlert(error.message);
      }
    } finally {
      saveTxBtn.disabled = false;
      saveTxBtn.textContent = defaultLabel;
    }
  });
}
