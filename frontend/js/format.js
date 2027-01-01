// Dữ liệu tĩnh, định dạng số / tiền / ngày và các hàm tính toán dùng chung cho mọi trang.
/**
 * Tỷ giá USD → EUR tạm và ngày của nó; được thay bằng tỷ giá ECB mới nhất khi tải trang (loadFx trong store.js).
 */
let FX_USD_TO_EUR = 0.92;
let FX_DATE = "";
/** Tỷ giá tự nhập theo tháng: { "yyyy-MM": số USD của 1 EUR } (trang Tỷ giá). */
let FX_MONTHLY = {};
/**
 * Tỷ giá tự nhập cho riêng một ngày: { "yyyy-MM-dd": số USD của 1 EUR }; ngày có số này không dùng tỷ giá tháng.
 */
let FX_DAILY = {};
/** Phạm vi khoản chi (sửa được) và nhóm loại cho báo cáo: tải từ backend trong reload(). */
const SCOPES = [];
const CATEGORY_GROUPS = [];
/**
 * Trạng thái đơn (khoản thu) người dùng tự tạo: { id, name, color (#RRGGBB), isDefault, used }; tải từ backend trong
 * reload(). Trạng thái có isDefault là trạng thái đơn mới nhận khi thêm tay hoặc nhập từ Etsy.
 */
const ORDER_STATUSES = [];
/**
 * Shop: { id, name, color (#RRGGBB), used, configured (đã điền key Etsy), apiKeyHint, connected (đã kết nối Etsy),
 * etsyShopId, manualEtsyShopId }; tải từ backend trong reload(). Key Etsy không bao giờ tải về trình duyệt.
 */
const SHOPS = [];
/**
 * Nhóm sản phẩm (loại thu) và loại chi: giá trị mặc định, được thay bằng dữ liệu backend trong reload().
 */
const INCOME_CATEGORIES = [{ id: 1, name: "Bán hàng" }, { id: 2, name: "Thu khác" }];
const EXPENSE_CATEGORIES = [
  { id: 3, name: "Nguyên vật liệu" }, { id: 4, name: "Bao bì / đóng gói" },
  { id: 5, name: "Vận chuyển" }, { id: 6, name: "Quảng cáo" },
  { id: 7, name: "Phí dịch vụ" }, { id: 8, name: "Lương nhân viên" },
  { id: 9, name: "Điện / nước / Internet" }, { id: 10, name: "Thuê mặt bằng" },
  { id: 11, name: "Công cụ / thiết bị" }, { id: 12, name: "Chi khác" },
];

/** Màu dùng cho biểu đồ: thu, chi và bảng màu cho các phần. */
const CHART_INCOME = "#0071e3";
const CHART_EXPENSE = "#b3261e";
const CHART_PALETTE = ["#0071e3", "#b3261e", "#1d7a4c", "#9a6700", "#0058b8", "#2b93f0"];

/** Escape chuỗi trước khi chèn vào HTML. */
function esc(v) {
  return String(v ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);
}

/**
 * Nút "?" nhỏ đặt ở góc phải trên của ô chỉ số; bấm vào thì hiện khung cách tính (xử lý chung ở app.js).
 * `lines`: các dòng giải thích, thường là công thức rồi đến phép tính với số đang hiện.
 */
function helpTipHtml(title, lines) {
  return `<button type="button" class="kpi-help" data-help-title="${esc(title)}" data-help="${esc(lines.filter(Boolean).join("\n"))}" title="Cách tính" aria-label="Cách tính: ${esc(title)}">?</button>`;
}

/** Các cột của bảng khoản thu: mã, nhãn, có hiện mặc định không (def), có bắt buộc hiện không (lock). */
const INCOME_COLS = [
  { id: "order", label: "Mã đơn", def: true },
  { id: "product", label: "Sản phẩm", def: true, lock: true },
  { id: "category", label: "Nhóm sản phẩm", def: true },
  { id: "date", label: "Ngày", def: true },
  { id: "region", label: "Khu vực", def: true },
  { id: "qty", label: "SL", def: true },
  { id: "item", label: "Giá bán", def: true },
  { id: "discount", label: "Giảm giá", def: true },
  { id: "subtotal", label: "Thành tiền", def: false },
  { id: "ship", label: "Vận chuyển", def: false },
  { id: "amount", label: "Trước thuế", def: false },
  { id: "taxPercent", label: "% thuế", def: true },
  { id: "tax", label: "Thuế (tiền)", def: false },
  { id: "afterTax", label: "Sau thuế", def: true },
  { id: "fx", label: "Tỷ giá", def: true },
  { id: "costBefore", label: "Xưởng / Ship trước thuế", def: true },
  { id: "costTax", label: "Thuế xưởng / ship", def: true },
  { id: "cost", label: "Xưởng / Ship sau thuế", def: true },
  { id: "profit", label: "Lợi nhuận", def: true },
  { id: "source", label: "Nguồn", def: true },
];
/** Các cột của bảng khoản chi. */
const EXPENSE_COLS = [
  { id: "product", label: "Nội dung", def: true, lock: true },
  { id: "payee", label: "Bên nhận", def: true },
  { id: "category", label: "Loại chi", def: true },
  { id: "date", label: "Ngày", def: true },
  { id: "origin", label: "Phạm vi", def: true },
  { id: "invoice", label: "ID hóa đơn", def: true },
  { id: "amount", label: "Trước thuế", def: false },
  { id: "taxPercent", label: "% thuế", def: true },
  { id: "afterTax", label: "Sau thuế", def: true },
  { id: "source", label: "Nguồn", def: true },
];

/** Danh sách cột của bảng khoản thu hoặc khoản chi. */
function colDefs(kind) {
  return kind === "expense" ? EXPENSE_COLS : INCOME_COLS;
}
/** Cột nào hiện mặc định: { mã cột: true / false }. */
function defaultColMap(kind) {
  return Object.fromEntries(colDefs(kind).map((c) => [c.id, Boolean(c.def)]));
}
/**
 * Cột nào đang hiện (đọc lựa chọn đã lưu trong localStorage; cột bắt buộc luôn hiện; lỗi thì dùng mặc định).
 */
function loadCols(kind) {
  const base = defaultColMap(kind);
  try {
    const saved = JSON.parse(localStorage.getItem("fm_cols_v3_" + kind) || "null");
    if (!saved || typeof saved !== "object") return base;
    colDefs(kind).forEach((c) => {
      if (c.lock) base[c.id] = true;
      else if (saved[c.id] != null) base[c.id] = Boolean(saved[c.id]);
    });
  } catch {
    /* bỏ qua */
  }
  return base;
}
/** Thứ tự cột đã lưu; cột mới chưa có trong thứ tự đã lưu được thêm vào cuối. */
function loadColOrder(kind) {
  const ids = colDefs(kind).map((c) => c.id);
  try {
    const saved = JSON.parse(localStorage.getItem("fm_col_order_v3_" + kind) || "null");
    if (!Array.isArray(saved)) return ids;
    return [...saved.filter((id) => ids.includes(id)), ...ids.filter((id) => !saved.includes(id))];
  } catch {
    return ids;
  }
}
/** Lưu lựa chọn cột hiện và thứ tự cột vào localStorage. */
function saveCols(kind, map, order) {
  localStorage.setItem("fm_cols_v3_" + kind, JSON.stringify(map));
  if (Array.isArray(order)) localStorage.setItem("fm_col_order_v3_" + kind, JSON.stringify(order));
}

/**
 * Làm tròn 2 chữ số, nửa xa số 0 (giống MidpointRounding.AwayFromZero của backend).
 * Bỏ sai số dấu phẩy động trước khi làm tròn: 1.005 * 100 = 100.49999… phải ra 1.01 chứ không phải 1.00.
 */
function round2(n) {
  const v = Number(n) || 0;
  return (Math.sign(v) * Math.round(Number((Math.abs(v) * 100).toPrecision(12)))) / 100;
}
/** Số sau thuế = số trước thuế × (1 + % thuế), làm tròn 2 chữ số. */
function afterTax(amount, pct) {
  return round2((Number(amount) || 0) * (1 + (Number(pct) || 0) / 100));
}
/** Chú thích hiện khi di chuột vào số tiền tự tính. */
const AUTO_MONEY_TITLE = "Tự tính (không có số từ Etsy / chưa nhập): đơn giá × số lượng, thành tiền + giảm giá";
/**
 * Giá bán (tổng giá sản phẩm, chưa trừ giảm giá) của khoản thu: `{ value, auto }`, không đủ dữ liệu thì null.
 * Ưu tiên số đã lưu (đơn Etsy: total_price lấy từ Etsy); thiếu thì tự tính = đơn giá × số lượng,
 * hoặc thành tiền + giảm giá. `auto` = true khi là số tự tính.
 */
function itemTotalOf(r) {
  const saved = Number(r.itemTotal);
  if (saved) return { value: saved, auto: false };
  const unit = Number(r.unitPrice);
  if (unit) return { value: round2(unit * (Number(r.productQty) || 1)), auto: true };
  const sub = Number(r.subtotal);
  if (sub) return { value: round2(sub + (Number(r.discountAmount) || 0)), auto: true };
  return null;
}
/** Giảm giá của khoản thu: số đã lưu (đơn Etsy: discount_amt), thiếu thì tự tính = giá bán − thành tiền; không có thì null. */
function discountOf(r) {
  const saved = Number(r.discountAmount);
  if (saved) return { value: saved, auto: false };
  const item = itemTotalOf(r);
  const sub = Number(r.subtotal);
  return item && sub && item.value > sub ? { value: round2(item.value - sub), auto: true } : null;
}
/** Thành tiền = giá bán − giảm giá; chưa có giá bán thì dùng số đã lưu, không có thì null. */
function subtotalOf(r) {
  const item = itemTotalOf(r);
  if (item) return round2(item.value - (discountOf(r)?.value || 0));
  const saved = Number(r.subtotal);
  return saved || null;
}
/**
 * Số sau thuế của khoản: dùng số đã lưu (đơn Etsy trong EU: tiền nhận về đã là tiền sau thuế), không có thì tự tính.
 */
function afterTaxOf(r) {
  const saved = Number(r.amountAfterTax);
  return r.amountAfterTax != null && Number.isFinite(saved) ? saved : afterTax(r.amount, r.taxPercent);
}
/**
 * Tỷ giá 1 EUR = ? USD dùng cho ngày `iso` (không truyền = hôm nay): tỷ giá tự nhập của riêng ngày đó,
 * không có thì tỷ giá tự nhập của tháng. Tháng chưa nhập (vd tháng hiện tại chưa có thông báo) mặc định là 1.
 */
function eurToUsdOn(iso) {
  const day = String(iso || localISO(new Date()));
  const daily = Number(FX_DAILY[day.slice(0, 10)]);
  if (daily > 0) return daily;
  const manual = Number(FX_MONTHLY[day.slice(0, 7)]);
  return manual > 0 ? manual : 1;
}
/** Ngày `iso` có tỷ giá tự nhập riêng không. */
const hasDailyRate = (iso) => Number(FX_DAILY[String(iso || "").slice(0, 10)]) > 0;
/** Tháng của `iso` đã tự nhập tỷ giá chưa. */
const hasMonthlyRate = (iso) => Number(FX_MONTHLY[String(iso || "").slice(0, 7)]) > 0;
/** Loại tiền lưu của một khoản: "EUR" hoặc "USD" (khoản cũ / không ghi = USD). */
const currencyOf = (code) => (String(code || "").toUpperCase() === "EUR" ? "EUR" : "USD");
/** Số tiền `v` (loại tiền `currency`) quy sang USD theo tỷ giá ngày `iso`, không làm tròn. */
function usdOf(v, currency, iso) {
  if (v == null || v === "") return v;
  const n = Number(v);
  return currencyOf(currency) === "EUR" ? n * eurToUsdOn(iso) : n;
}
/** USD → tiền hiển thị. Có `iso` thì quy đổi theo tỷ giá của tháng đó (như Excel: USD ÷ tỷ giá tháng). */
function toDisplay(n, ccy, iso) {
  const v = Number(n) || 0;
  return ccy === "EUR" ? round2(v / eurToUsdOn(iso)) : v;
}
/**
 * Số gõ theo loại tiền đang xem `ccy` → USD (làm tròn 2 chữ số) theo tỷ giá ngày `iso`; ô trống / sai thì null.
 */
function fromDisplay(n, ccy, iso) {
  if (n === "" || n == null) return null;
  const v = Number(n);
  if (!Number.isFinite(v)) return null;
  return ccy === "EUR" ? round2(v * eurToUsdOn(iso)) : round2(v);
}
/** Như fromDisplay nhưng ô trống / sai thì trả `fallback`. */
function fromDisplayNum(n, ccy, fallback = 0, iso) {
  const v = fromDisplay(n, ccy, iso);
  return v == null ? fallback : v;
}
/** Số USD hiện theo loại tiền đang xem `ccy` (quy theo tỷ giá ngày `iso`), đã định dạng $ / €. */
function money(n, ccy, iso) {
  return fmtCcy(toDisplay(n, ccy, iso), ccy);
}
/** Định dạng số đã ở đúng loại tiền `ccy` (không quy đổi). */
function fmtCcy(v, ccy) {
  if (ccy === "EUR") return new Intl.NumberFormat("de-DE", { style: "currency", currency: "EUR" }).format(Number(v) || 0);
  return new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(Number(v) || 0);
}
/** Định dạng số tiền USD ($1,234.56). */
function usd(n) {
  return new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(Number(n) || 0);
}
/** Nhãn phần trăm, ví dụ "19%". */
const pctLabel = (n) => `${Number(n) || 0}%`;
/** Ngày yyyy-MM-dd → dd/MM/yyyy. */
const dmy = (iso) => (iso || "").split("-").reverse().join("/");
/** Tên hiển thị của nguồn khoản: Etsy, Excel, Từ khoản thu, Nhập tay. */
const sourceLabel = (v) => (v === "ETSY" ? "Etsy" : v === "EXCEL_IMPORT" ? "Excel" : v === "LINKED" ? "Từ khoản thu" : "Nhập tay");
/** Câu báo khi cố sửa trường bị khóa của đơn Etsy. */
const ETSY_READONLY = "Đơn nhập từ Etsy chỉ sửa được số tiền, loại tiền và nhóm sản phẩm (nhấp đúp vào ô trong panel chi tiết).";
/** Khoản chi phí quảng cáo Etsy của một tháng (mã ADS-yyyy-MM): nhập từ Etsy nhưng sửa được số tiền. */
const isEtsyAds = (r) => r?.source === "ETSY" && String(r.orderCode || "").startsWith("ADS-");
/** Khoản Etsy bị khóa sửa (đơn hàng); phí quảng cáo thì không. */
const isEtsyLocked = (r) => r?.source === "ETSY" && !isEtsyAds(r);
/** Mã đơn dạng link mở trang chi tiết đơn trong Shop Manager của Etsy (tab mới). Không phải đơn Etsy thì chỉ hiện mã. */
function orderCodeHtml(code, isEtsy) {
  if (!code) return '<span class="cell-code">—</span>';
  if (!isEtsy || !/^\d+$/.test(String(code))) return `<span class="cell-code">${esc(code)}</span>`;
  const url = `https://www.etsy.com/your/orders/sold?order_id=${encodeURIComponent(code)}`;
  return `<a class="cell-code etsy-order-link" href="${url}" target="_blank" rel="noopener" data-action="open-link"
    title="Mở đơn này trong Shop Manager của Etsy">${esc(code)}${icon("external-link", 11)}</a>`;
}
/** Tên khu vực bán: Trong EU / Ngoài EU. */
const saleRegionLabel = (v) => (v === "IN_EU" ? "Trong EU" : v === "OUTSIDE_EU" ? "Ngoài EU" : "—");
/** Tên phạm vi khoản chi; `v` là id phạm vi (dạng chuỗi). Dữ liệu cũ có thể còn mã DOMESTIC / INTERNATIONAL. */
const originScopeLabel = (v) =>
  SCOPES.find((x) => String(x.id) === String(v))?.name || (v === "INTERNATIONAL" ? "Quốc tế" : v === "DOMESTIC" ? "Nội địa" : "—");
/**
 * Các khoản chi tiền xưởng / tiền ship gắn với khoản thu `income` (USD): `total` = đã trả (gồm thuế),
 * `before` = trước thuế, `tax` = phần thuế (lấy total − before để trước thuế + thuế luôn khớp số đã trả).
 */
function costOf(income, expenses) {
  const items = expenses.filter((x) => x.linkedIncomeId != null && String(x.linkedIncomeId) === String(income.id));
  const total = round2(items.reduce((t, x) => t + afterTaxOf(x), 0));
  const before = round2(items.reduce((t, x) => t + Number(x.amount), 0));
  return { items, total, before, tax: round2(total - before) };
}
/**
 * Lợi nhuận của đơn (USD) = trước thuế − tiền xưởng trước thuế (ngoài EU) / tiền ship trước thuế (trong EU).
 * Phần thuế trong tiền xưởng / tiền ship được khấu trừ nên không trừ vào lợi nhuận.
 */
function profitOf(income, expenses) {
  return round2(Number(income.amount) - costOf(income, expenses).before);
}
/**
 * Lợi nhuận của đơn theo loại tiền đang xem `ccy` = trước thuế (quy theo ngày khoản thu) − tiền xưởng / ship trước thuế
 * (quy theo ngày khoản chi). Trừ trên hai số đã quy đổi, đúng như hai cột đang hiện, để không lệch 1 xu do làm tròn
 * hai lần khi tính bằng USD rồi mới đổi.
 */
function profitIn(income, expenses, ccy) {
  const cost = costOf(income, expenses);
  const date = income.incomeDate;
  const costBefore = cost.items.length ? toDisplay(cost.before, ccy, cost.items[0].expenseDate || date) : 0;
  return round2(toDisplay(income.amount, ccy, date) - costBefore);
}
/** Tên chi phí gắn với đơn: trong EU là tiền ship, ngoài EU là tiền xưởng. */
const costKindLabel = (income) => (income?.saleRegion === "IN_EU" ? "Tiền ship" : "Tiền xưởng");
/** Nhãn của khoản thu chưa chọn nhóm sản phẩm. */
const NO_GROUP = "Chưa phân nhóm";
/** Tên danh mục theo id trong danh sách; không có thì gạch ngang. */
function catName(list, id) {
  return list.find((c) => c.id === id)?.name || "—";
}
/** Class màu (8 màu xoay vòng) cho nhãn danh mục theo id. */
function catTone(id) {
  return `cat-tone-${Math.abs((Number(id) || 0) - 1) % 8}`;
}
/** Tháng yyyy-MM của ngày yyyy-MM-dd. */
function monthKey(iso) {
  return (iso || "").slice(0, 7);
}
/** Ngày cuối của tháng yyyy-MM, dạng yyyy-MM-dd. */
function lastDayOfMonth(ym) {
  const [y, m] = String(ym).split("-").map(Number);
  const d = new Date(y, m, 0).getDate();
  return `${y}-${String(m).padStart(2, "0")}-${String(d).padStart(2, "0")}`;
}
/** Nhãn ngắn của tháng: "T9". */
function monthLabel(key) {
  const m = Number(key.slice(5));
  return Number.isFinite(m) ? `T${m}` : key;
}
/**
 * Gộp thu / chi (trước thuế) theo tháng, sắp tháng tăng dần, để vẽ biểu đồ. `amountOf(x)` là số tiền cộng vào của
 * từng khoản (mặc định số USD; trang Báo cáo truyền số đã quy theo tỷ giá ngày của chính khoản đó).
 */
function monthlyFrom(inc, exp, amountOf = (x) => Number(x.amount)) {
  const map = {};
  inc.forEach((x) => {
    const k = monthKey(x.incomeDate);
    if (!k) return;
    map[k] = map[k] || { key: k, m: monthLabel(k), income: 0, expense: 0 };
    map[k].income += amountOf(x);
  });
  exp.forEach((x) => {
    const k = monthKey(x.expenseDate);
    if (!k) return;
    map[k] = map[k] || { key: k, m: monthLabel(k), income: 0, expense: 0 };
    map[k].expense += amountOf(x);
  });
  return Object.values(map).sort((a, b) => a.key.localeCompare(b.key));
}
/** Gộp số tiền theo danh mục, kèm % trên tổng (khoản thu chưa có nhóm gộp vào "Chưa phân nhóm"). */
function groupByCat(list, cats) {
  const map = {};
  list.forEach((e) => {
    const n = e.categoryId == null ? NO_GROUP : catName(cats, e.categoryId);
    map[n] = (map[n] || 0) + e.amount;
  });
  const total = Object.values(map).reduce((a, b) => a + b, 0) || 1;
  return Object.entries(map).map(([name, amount]) => ({
    name,
    amount,
    pct: Number(((amount / total) * 100).toFixed(1)),
  }));
}
/** Tổng số tiền trước thuế của danh sách khoản. */
function sum(list) {
  return list.reduce((a, x) => a + Number(x.amount), 0);
}
/** Ngày có nằm trong khoảng from..to không (để trống đầu nào thì không giới hạn đầu đó). */
function inRange(date, from, to) {
  if (from && date < from) return false;
  if (to && date > to) return false;
  return true;
}
/** Màu trạng thái dùng được trong CSS: đúng dạng #RRGGBB thì giữ, không thì màu xám. */
function statusColor(c) {
  return /^#[0-9a-f]{6}$/i.test(String(c || "")) ? c : "#64748B";
}
/** Trạng thái mặc định (đơn mới nhận trạng thái này); chưa có trạng thái nào thì null. */
function defaultStatus() {
  return ORDER_STATUSES.find((x) => x.isDefault) || ORDER_STATUSES[0] || null;
}
/**
 * Trạng thái hiển thị của khoản. Khoản thu: trạng thái đơn đã chọn { t: tên, color }, chưa có thì null. Khoản chi
 * không có trạng thái riêng: đã ghi vào sổ là hoàn tất.
 */
function recStatus(kind, rec) {
  if (kind !== "income") return { t: "Hoàn tất", color: "" };
  const st = ORDER_STATUSES.find((x) => String(x.id) === String(rec?.statusId));
  return st ? { t: st.name, color: statusColor(st.color) } : null;
}
/**
 * HTML nhãn trạng thái. Trạng thái đơn tô theo màu người dùng chọn (biến CSS --st) và không dịch tên; khoản chi dùng
 * nhãn xanh "Hoàn tất". `st` null thì không hiện gì.
 */
function statusBadgeHtml(st, extraCls = "") {
  if (!st) return "";
  const cls = `badge${extraCls ? ` ${extraCls}` : ""}`;
  return st.color
    ? `<span class="${cls} status-badge" style="--st: ${statusColor(st.color)}" translate="no">${esc(st.t)}</span>`
    : `<span class="${cls} ok">${esc(st.t)}</span>`;
}
/** Shop theo id; không có (hoặc khoản không thuộc shop nào) thì null. */
function shopById(id) {
  return id == null || id === "" ? null : SHOPS.find((x) => String(x.id) === String(id)) || null;
}
/**
 * HTML nhãn shop của khoản, tô theo màu shop, không dịch tên. Chỉ hiện khi có từ 2 shop trở lên (một shop thì nhãn không
 * giúp phân biệt gì); khoản không thuộc shop nào thì không hiện. `force` = hiện cả khi chỉ có một shop.
 */
function shopBadgeHtml(id, extraCls = "", force = false) {
  const shop = shopById(id);
  if (!shop || (SHOPS.length < 2 && !force)) return "";
  return `<span class="badge status-badge shop-badge${extraCls ? ` ${extraCls}` : ""}" style="--st: ${statusColor(shop.color)}" translate="no">${esc(shop.name)}</span>`;
}
// ---- Kiểm tra khoản chi
/** Các mục phải có trước khi đánh dấu khoản chi "Đã kiểm tra": [mã backend trả ở missingForCheck, tên hiện], theo thứ tự hiện. */
const CHECK_ITEMS = [
  ["description", "Nội dung"],
  ["category", "Loại chi"],
  ["amount", "Số tiền"],
  ["payee", "Bên nhận"],
  ["originScope", "Phạm vi nguồn"],
  ["invoiceId", "ID hóa đơn"],
  ["invoiceFile", "File hóa đơn"],
];
/** Lý do không sửa / xóa được khoản chi đã đánh dấu kiểm tra. */
const CHECKED_READONLY = "Khoản chi đã kiểm tra nên đang khóa. Bấm \"Bỏ kiểm tra\" trong panel chi tiết để sửa.";
/** Hai mục thuộc về hóa đơn: thiếu một trong hai thì nhãn là "Chưa có hóa đơn". */
const CHECK_INVOICE_ITEMS = ["invoiceId", "invoiceFile"];
/** Tên hiện của các mã mục còn thiếu, theo thứ tự CHECK_ITEMS. */
function checkLabels(codes) {
  return CHECK_ITEMS.filter(([c]) => (codes || []).includes(c)).map(([, t]) => t);
}
/**
 * Trạng thái kiểm tra của khoản chi, dùng cho nhãn và bộ lọc:
 * "checked" = đã kiểm tra (đang khóa); "noInvoice" = còn thiếu ID hoặc file hóa đơn; "missing" = thiếu mục khác;
 * "ready" = đủ thông tin, chờ kiểm tra. Danh sách mục thiếu lấy từ backend (missingForCheck).
 */
function checkStateOf(rec) {
  if (rec?.checkedAt) return "checked";
  const missing = rec?.missingForCheck || [];
  if (missing.some((c) => CHECK_INVOICE_ITEMS.includes(c))) return "noInvoice";
  return missing.length ? "missing" : "ready";
}
/** Lựa chọn của bộ lọc "Kiểm tra" ở trang Khoản chi. "incomplete" gồm cả khoản chưa có hóa đơn. */
const CHECK_FILTERS = [
  ["", "Tất cả"],
  ["checked", "Đã kiểm tra"],
  ["ready", "Chờ kiểm tra"],
  ["incomplete", "Thiếu thông tin"],
  ["noInvoice", "Chưa có hóa đơn"],
];
/** Khoản chi `rec` có hợp bộ lọc kiểm tra `filter` không (mã trong CHECK_FILTERS; rỗng = mọi khoản). */
function matchesCheck(rec, filter) {
  if (!filter) return true;
  const state = checkStateOf(rec);
  return filter === "incomplete" ? state === "noInvoice" || state === "missing" : state === filter;
}
/**
 * HTML nhãn kiểm tra của khoản chi ở danh sách: "Đã kiểm tra" (có biểu tượng khóa), "Chưa có hóa đơn",
 * "Thiếu N mục" hoặc "Chờ kiểm tra". Rê chuột vào nhãn thấy các mục còn thiếu.
 */
function checkBadgeHtml(rec, extraCls = "") {
  const state = checkStateOf(rec);
  const missing = checkLabels(rec?.missingForCheck);
  const cls = `badge check-badge is-${state}${extraCls ? ` ${extraCls}` : ""}`;
  const title = missing.length ? ` title="${esc(`Còn thiếu: ${missing.join(", ")}`)}"` : "";
  if (state === "checked") {
    return `<span class="${cls}" title="Đã kiểm tra lúc ${esc(new Date(rec.checkedAt).toLocaleString("vi-VN"))} · đang khóa">${icon("lock", 11)} Đã kiểm tra</span>`;
  }
  if (state === "noInvoice") return `<span class="${cls}"${title}>Chưa có hóa đơn</span>`;
  if (state === "missing") return `<span class="${cls}"${title}>Thiếu ${missing.length} mục</span>`;
  return `<span class="${cls}" title="Đủ thông tin, mở chi tiết để đánh dấu đã kiểm tra">Chờ kiểm tra</span>`;
}
/** Tên kênh bán. */
function salesChannelLabel(v) {
  const map = {
    ETSY_STORE: "Etsy Store",
    WEBSITE_DIRECT: "Website Direct",
    INSTAGRAM_SHOP: "Instagram Shop",
    LOCAL_MARKET: "Local Market",
    B2B_WHOLESALE: "B2B Wholesale",
  };
  return map[v] || "—";
}
/** Tên phương thức thanh toán. */
function paymentMethodLabel(v) {
  const map = {
    CREDIT_CARD: "Thẻ tín dụng",
    BANK_TRANSFER: "Chuyển khoản",
    CASH: "Tiền mặt",
    PAYPAL: "PayPal",
  };
  return map[v] || "—";
}
/** Giá trị số cho ô nhập: 0 giữ nguyên, trống / null thành chuỗi rỗng. */
function valNum(v) {
  return v === 0 || v ? v : "";
}
/** Ngày theo giờ máy, dạng YYYY-MM-DD. */
function localISO(d) {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
}
/** Sinh các <option>; `selected` so sánh dạng chuỗi. */
function optionsHtml(items, selected) {
  return items
    .map(([v, label]) => `<option value="${esc(v)}"${String(v) === String(selected ?? "") ? " selected" : ""}>${esc(label)}</option>`)
    .join("");
}
/** Lựa chọn loại tiền cho các ô chọn. */
const CCY_OPTIONS = [["USD", "USD ($)"], ["EUR", "EUR (€)"]];

/**
 * Card "Phân bổ ngoại tệ": ước tính tỷ trọng doanh thu theo loại tiền dựa trên khu vực bán
 * (đơn bán trong EU coi là thu bằng EUR, còn lại USD). `cls` = class của khung card.
 */
function fxCardHtml(incomes, ccy, cls = "card") {
  const total = sum(incomes);
  const eur = sum(incomes.filter((x) => x.saleRegion === "IN_EU"));
  const eurPct = total ? Math.round((eur / total) * 100) : 0;
  const usdPct = total ? 100 - eurPct : 0;
  const row = (label, pct, amount, barCls, extra = "") => `
    <div class="fx-line"><span>${label}</span><b>${pct}% <em>· ${esc(money(amount, ccy))}</em></b></div>
    <div class="fx-bar"><div class="${barCls}" style="width: ${pct}%;${extra}"></div></div>`;
  return `
    <article class="${cls} fx-card">
      <h3 class="section-title">Phân bổ ngoại tệ</h3>
      <p class="muted">Tỷ trọng doanh thu theo loại tiền · ước tính theo khu vực bán (trong EU = EUR)</p>
      <div class="fx-row">
        ${row("$ USD (Đô la Mỹ)", usdPct, total - eur, "fx-usd")}
        ${row("€ EUR (Euro)", eurPct, eur, "fx-eur", " margin-left: auto")}
      </div>
    </article>`;
}

/**
 * Ô ngày gõ số dạng dd/mm/yyyy + nút lịch. Ô ngày có sẵn của trình duyệt báo "change" ngay khi gõ 1 chữ số
 * (gõ "2" đã thành 02) nên trang vẽ lại và mất số gõ tiếp; ô này chỉ áp dụng khi gõ xong (Enter / bấm ra ngoài).
 * Giá trị thật vẫn nằm trong <input type="date"> ẩn mang `nativeAttrs` (data-field, data-filter, name…),
 * nên các trang giữ nguyên cách đọc giá trị và bắt sự kiện "change" như cũ. Xử lý gõ phím: app.js.
 */
function dateFieldHtml(key, iso, nativeAttrs, label, cls = "") {
  return `
    <span class="date-field${cls ? ` ${cls}` : ""}">
      <input type="text" class="date-text" data-date-key="${esc(key)}" value="${esc(dmy(iso || ""))}" placeholder="dd/mm/yyyy"
        inputmode="numeric" maxlength="10" autocomplete="off" aria-label="${esc(label)}" />
      <button type="button" class="date-pick-btn" tabindex="-1" aria-label="Chọn ${esc(label.toLowerCase())} trên lịch">${icon("calendar", 15)}</button>
      <input type="date" class="date-native" ${nativeAttrs} value="${esc(iso || "")}" tabindex="-1" aria-hidden="true" />
    </span>`;
}

/** "29/9/2026", "29.09.26", "29092026" → "2026-09-29"; rỗng → ""; sai → null. */
function parseDmy(text) {
  const t = String(text || "").trim();
  if (!t) return "";
  const m = t.match(/^(\d{1,2})[/.\-\s](\d{1,2})[/.\-\s](\d{2}|\d{4})$/) || t.match(/^(\d{2})(\d{2})(\d{4})$/);
  if (!m) return null;
  const d = Number(m[1]), mo = Number(m[2]), y = m[3].length === 2 ? 2000 + Number(m[3]) : Number(m[3]);
  const dt = new Date(y, mo - 1, d);
  return dt.getFullYear() === y && dt.getMonth() === mo - 1 && dt.getDate() === d ? localISO(dt) : null;
}
