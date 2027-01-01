// Xuất báo cáo ra Excel (ExcelJS) và PDF (pdfmake). Thư viện chỉ được tải khi bấm nút xuất.
// `r` là dữ liệu báo cáo do ReportsPage tính: { from, to, ccy, filterLabel, inc, exp, tin, tex, profit, ... }
/** Địa chỉ thư viện cần tải cho từng loại file xuất. */
const EXPORT_LIBS = {
  excel: ["https://cdn.jsdelivr.net/npm/exceljs@4.4.0/dist/exceljs.min.js"],
  pdf: [
    "https://cdn.jsdelivr.net/npm/pdfmake@0.2.20/build/pdfmake.min.js",
    "https://cdn.jsdelivr.net/npm/pdfmake@0.2.20/build/vfs_fonts.js",
  ],
};
/** Bảng màu cho các phần của biểu đồ trong báo cáo. */
const REPORT_PALETTE = ["#4F46E5", "#059669", "#F59E0B", "#DC2626", "#0EA5E9", "#8B5CF6", "#EC4899", "#14B8A6", "#F97316", "#64748B"];
/** Màu chữ, nền, đường kẻ và màu thu / chi / lợi nhuận dùng trong báo cáo. */
const RC = {
  ink: "#1E1B4B", text: "#334155", muted: "#64748B", line: "#E2E8F0", soft: "#F8FAFC",
  primary: "#4F46E5", primarySoft: "#EEF2FF", income: "#2563EB", expense: "#DC2626", profit: "#059669",
};

/** Các thư viện đã tải (địa chỉ → Promise), để không tải lại. */
const loadedScripts = {};
/** Tải một file JS từ CDN một lần (lần sau dùng lại kết quả). */
function loadScript(src) {
  loadedScripts[src] = loadedScripts[src] || new Promise((resolve, reject) => {
    const el = document.createElement("script");
    el.src = src;
    el.onload = resolve;
    el.onerror = () => {
      delete loadedScripts[src];
      el.remove();
      reject(new Error("Không tải được thư viện xuất file. Hãy kiểm tra kết nối mạng."));
    };
    document.head.appendChild(el);
  });
  return loadedScripts[src];
}
/** Tải lần lượt các thư viện (tuần tự vì vfs_fonts cần pdfmake tải trước). */
async function loadLibs(list) {
  for (const src of list) await loadScript(src);
}

// ---------------------------------------------------------------- Tính toán dùng chung

/** Tên file báo cáo theo kỳ, ví dụ bao-cao-tai-chinh_2026-01-01_2026-03-31.xlsx (`ext` gồm cả hậu tố ngôn ngữ như de.xlsx). */
const reportFileName = (r, ext) => `bao-cao-tai-chinh_${r.from || "tat-ca"}_${r.to || "tat-ca"}.${ext}`;
/** Tỷ lệ phần trăm của part trên total (total = 0 thì 0). */
const pctOf = (part, total) => (total ? (part / total) * 100 : 0);
/** Định dạng phần trăm 1 chữ số thập phân, dấu phẩy: "12,5%". */
const fmtPct = (n) => `${n.toFixed(1).replace(".", ",")}%`;
/** Số sau thuế của khoản (không có thì số trước thuế). */
const netOf = (x) => Number(x.amountAfterTax ?? x.amount) || 0;

/**
 * Số liệu báo cáo từ các khoản thu / chi đã lọc (trang Báo cáo, xuất Excel / PDF).
 * `filter` = { kind, group, cats, src }: bộ lọc dạng thô để PDF tự ghép bằng ngôn ngữ đang in; `filterLabel` là bản tiếng Việt.
 */
function reportData({ from, to, ccy, inc, exp, filterLabel, filter }) {
  const amt = (x) => rowMoney(x, x.amount, ccy);
  const tin = round2(inc.reduce((a, x) => a + amt(x), 0));
  const tex = round2(exp.reduce((a, x) => a + amt(x), 0));
  const days = {};
  inc.forEach((x) => { days[x.incomeDate] = days[x.incomeDate] || { d: x.incomeDate, income: 0, expense: 0 }; days[x.incomeDate].income += amt(x); });
  exp.forEach((x) => { days[x.expenseDate] = days[x.expenseDate] || { d: x.expenseDate, income: 0, expense: 0 }; days[x.expenseDate].expense += amt(x); });
  return {
    from, to, ccy, inc, exp, tin, tex, filterLabel, filter,
    profit: round2(tin - tex),
    averageIncome: inc.length ? round2(tin / inc.length) : 0,
    incomeTax: round2(inc.reduce((a, x) => a + rowMoney(x, afterTaxOf(x), ccy) - amt(x), 0)),
    monthly: monthlyFrom(inc, exp, amt),
    daily: Object.values(days).sort((a, b) => a.d.localeCompare(b.d)),
  };
}

/** Ngày của một khoản thu hoặc khoản chi. */
const rowDate = (x) => x.incomeDate || x.expenseDate;

/**
 * Số USD `usd` của khoản `x` quy sang loại tiền `ccy` theo tỷ giá ngày / tháng của chính khoản đó (làm tròn 2 chữ số
 * như trang Khoản thu / chi), để tổng trong báo cáo, Excel và PDF khớp đúng với tổng ở trang danh sách.
 */
const rowMoney = (x, usd, ccy) => toDisplay(usd, ccy, rowDate(x));

/** Gom theo loại: tên, số khoản, số tiền (loại tiền `ccy`, quy theo tỷ giá từng khoản), tỷ trọng (%), sắp giảm dần. */
function groupCategories(list, cats, ccy) {
  const map = {};
  list.forEach((x) => {
    const name = x.categoryId == null ? NO_GROUP : catName(cats, x.categoryId);
    map[name] = map[name] || { name, count: 0, amount: 0 };
    map[name].count += 1;
    map[name].amount += rowMoney(x, Number(x.amount) || 0, ccy);
  });
  const total = Object.values(map).reduce((a, g) => a + g.amount, 0);
  return Object.values(map)
    .map((g) => ({ ...g, pct: pctOf(g.amount, total) }))
    .sort((a, b) => b.amount - a.amount);
}

/**
 * Top sản phẩm theo doanh thu (gộp theo tên sản phẩm). Chỉ tính khoản thu bán hàng (có mã đơn hoặc số lượng), bỏ các
 * khoản thu khác như workshop, hoàn phí. Số tiền theo loại tiền `ccy`, quy theo tỷ giá từng khoản.
 */
function topProducts(inc, limit = 10, ccy = "USD") {
  const map = {};
  inc.filter((x) => x.orderCode || x.productQty).forEach((x) => {
    const key = x.description;
    map[key] = map[key] || { name: key, orders: 0, qty: 0, amount: 0 };
    map[key].orders += 1;
    map[key].qty += Number(x.productQty) || 0;
    map[key].amount += rowMoney(x, Number(x.amount) || 0, ccy);
  });
  return Object.values(map).sort((a, b) => b.amount - a.amount).slice(0, limit);
}

/** Tất cả giao dịch trong kỳ, sắp theo ngày; số tiền theo loại tiền của báo cáo, quy theo tỷ giá từng khoản. */
function allTransactions(r) {
  return [
    ...r.inc.map((x) => ({ type: "Thu", date: x.incomeDate, desc: x.description, cat: x.categoryId == null ? NO_GROUP : catName(INCOME_CATEGORIES, x.categoryId), party: x.orderCode || "", ...pick3(x, r.ccy) })),
    ...r.exp.map((x) => ({ type: "Chi", date: x.expenseDate, desc: x.description, cat: catName(EXPENSE_CATEGORIES, x.categoryId), party: x.recipient || "", ...pick3(x, r.ccy) })),
  ].sort((a, b) => a.date.localeCompare(b.date) || a.type.localeCompare(b.type));
}
/**
 * Bộ số tiền của một khoản: trước thuế, % thuế, tiền thuế, sau thuế — theo loại tiền `ccy`, quy theo tỷ giá ngày của
 * chính khoản đó; thuế = sau thuế − trước thuế (giống trang Khoản thu / chi).
 */
function pick3(x, ccy = "USD") {
  const amount = rowMoney(x, Number(x.amount) || 0, ccy);
  const after = rowMoney(x, netOf(x), ccy);
  return { amount, taxPercent: Number(x.taxPercent) || 0, tax: round2(after - amount), after };
}

/** Cho trình duyệt tải file `blob` với tên `name` (tạo link tạm rồi bấm). */
function downloadBlob(blob, name) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = name;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

// ---------------------------------------------------------------- Excel

/** Các sheet chọn được khi xuất Excel: [khóa, tên sheet tiếng Việt, tên sheet tiếng Đức]. */
const EXCEL_SHEETS = [["inc", "Khoản thu", "Einnahmen"], ["exp", "Khoản chi", "Ausgaben"]];

/**
 * Cột chọn được của sheet Khoản thu. `header` / `de`: tên cột tiếng Việt / tiếng Đức; `fmt`: money / date / int /
 * pctRaw; `sum`: dòng tổng cộng cột này; `count`: dòng tổng ghi số khoản; `extra`: cột thêm, không chọn sẵn.
 */
const EXCEL_INCOME_COLS = [
  { key: "date", header: "Ngày", de: "Datum", fmt: "date", width: 12 },
  { key: "order", header: "Mã đơn", de: "Bestellnr.", width: 14 },
  { key: "desc", header: "Sản phẩm / nội dung", de: "Produkt / Beschreibung", width: 34, count: true },
  { key: "cat", header: "Nhóm sản phẩm", de: "Produktgruppe", width: 16 },
  { key: "channel", header: "Kênh bán", de: "Verkaufskanal", width: 16 },
  { key: "region", header: "Khu vực", de: "Region", width: 12 },
  { key: "qty", header: "SL", de: "Menge", fmt: "int", width: 7, sum: true },
  { key: "unit", header: "Đơn giá", de: "Stückpreis", fmt: "money", width: 12 },
  { key: "item", header: "Giá bán", de: "Verkaufspreis", fmt: "money", width: 13, sum: true },
  { key: "discount", header: "Giảm giá", de: "Rabatt", fmt: "money", width: 12, sum: true },
  { key: "subtotal", header: "Thành tiền", de: "Zwischensumme", fmt: "money", width: 14, sum: true },
  { key: "ship", header: "Vận chuyển", de: "Versand", fmt: "money", width: 12, sum: true },
  { key: "before", header: "Trước thuế", de: "Netto", fmt: "money", width: 14, sum: true },
  { key: "taxPct", header: "% thuế", de: "MwSt. %", fmt: "pctRaw", width: 9 },
  { key: "tax", header: "Thuế", de: "MwSt.", fmt: "money", width: 12, sum: true },
  { key: "after", header: "Sau thuế", de: "Brutto", fmt: "money", width: 14, sum: true },
  { key: "costBefore", header: "Xưởng / ship trước thuế", de: "Werkstatt / Versand netto", fmt: "money", width: 16, sum: true },
  { key: "costTax", header: "Thuế xưởng / ship", de: "MwSt. Werkstatt / Versand", fmt: "money", width: 15, sum: true },
  { key: "cost", header: "Xưởng / ship sau thuế", de: "Werkstatt / Versand brutto", fmt: "money", width: 16, sum: true },
  { key: "profit", header: "Lợi nhuận", de: "Gewinn", fmt: "money", width: 14, sum: true },
  { key: "note", header: "Ghi chú", de: "Notiz", width: 28 },
  { key: "source", header: "Nguồn", de: "Quelle", width: 14, extra: true },
  { key: "ref", header: "Mã tham chiếu", de: "Referenz", width: 18, extra: true },
  { key: "currency", header: "Lưu bằng", de: "Gespeichert in", width: 12, extra: true },
];

/** Cột chọn được của sheet Khoản chi (cùng quy ước với EXCEL_INCOME_COLS). */
const EXCEL_EXPENSE_COLS = [
  { key: "date", header: "Ngày", de: "Datum", fmt: "date", width: 12 },
  { key: "desc", header: "Nội dung", de: "Beschreibung", width: 34, count: true },
  { key: "cat", header: "Loại chi", de: "Ausgabenart", width: 22 },
  { key: "payee", header: "Bên nhận", de: "Empfänger", width: 22 },
  { key: "scope", header: "Phạm vi", de: "Bereich", width: 12 },
  { key: "method", header: "Phương thức", de: "Zahlungsart", width: 14 },
  { key: "before", header: "Trước thuế", de: "Netto", fmt: "money", width: 14, sum: true },
  { key: "taxPct", header: "% thuế", de: "MwSt. %", fmt: "pctRaw", width: 9 },
  { key: "tax", header: "Thuế", de: "MwSt.", fmt: "money", width: 12, sum: true },
  { key: "after", header: "Sau thuế", de: "Brutto", fmt: "money", width: 14, sum: true },
  { key: "note", header: "Ghi chú", de: "Notiz", width: 28 },
  { key: "order", header: "Mã đơn", de: "Bestellnr.", width: 14, extra: true },
  { key: "invoice", header: "ID hóa đơn", de: "Rechnungs-ID", width: 18, extra: true },
  { key: "source", header: "Nguồn", de: "Quelle", width: 14, extra: true },
  { key: "currency", header: "Lưu bằng", de: "Gespeichert in", width: 12, extra: true },
];

/**
 * Bản tiếng Đức có sẵn của chữ trong file Excel (tiêu đề, dòng tổng, bộ lọc, tên kênh / khu vực / phương thức / nguồn,
 * tên loại có sẵn của hệ thống). {0}, {1}… là chỗ chèn số liệu.
 */
const EXCEL_DE = {
  "DANH SÁCH KHOẢN THU": "EINNAHMENLISTE",
  "DANH SÁCH KHOẢN CHI": "AUSGABENLISTE",
  "NHÓM: {0}": "GRUPPE: {0}",
  "Khoản thu · {0} khoản": "Einnahmen · {0} Posten",
  "Khoản chi · {0} khoản": "Ausgaben · {0} Posten",
  "Không có khoản nào": "Keine Posten",
  "Tổng thu trước thuế": "Einnahmen netto gesamt",
  "Tổng chi trước thuế": "Ausgaben netto gesamt",
  "Chênh lệch (thu − chi)": "Differenz (Einnahmen − Ausgaben)",
  "Kỳ báo cáo: {0}": "Berichtszeitraum: {0}",
  "Tiền tệ: {0}": "Währung: {0}",
  "Xuất lúc {0}": "Exportiert am {0}",
  "Tất cả kỳ": "Alle Zeiträume",
  "Tổng cộng": "Summe",
  "{0} khoản": "{0} Posten",
  "Tất cả giao dịch": "Alle Buchungen",
  "Chỉ khoản thu": "Nur Einnahmen",
  "Chỉ khoản chi": "Nur Ausgaben",
  "Nhóm: {0}": "Gruppe: {0}",
  "Loại: {0}": "Kategorien: {0}",
  "Nguồn: {0}": "Quelle: {0}",
  "Nhập tay": "Manuell",
  "Từ khoản thu": "Aus Einnahme",
  "Trong EU": "Innerhalb der EU",
  "Ngoài EU": "Außerhalb der EU",
  "Thẻ tín dụng": "Kreditkarte",
  "Chuyển khoản": "Überweisung",
  "Tiền mặt": "Bargeld",
  "Chưa phân nhóm": "Ohne Gruppe",
  "Bán hàng": "Verkauf",
  "Thu khác": "Sonstige Einnahmen",
  "Nguyên vật liệu": "Material",
  "Bao bì / đóng gói": "Verpackung",
  "Vận chuyển": "Versand",
  "Quảng cáo": "Werbung",
  "Phí dịch vụ": "Servicegebühren",
  "Lương nhân viên": "Löhne",
  "Điện / nước / Internet": "Strom / Wasser / Internet",
  "Thuê mặt bằng": "Miete",
  "Công cụ / thiết bị": "Werkzeug / Geräte",
  "Chi khác": "Sonstige Ausgaben",
  "Tiền xưởng": "Werkstattkosten",
  "Phí ship": "Versandkosten",
  "Nội địa": "Inland",
  "Quốc tế": "International",
};

/**
 * Hàm dịch chữ của file Excel theo ngôn ngữ `lang`: `t(vi, a, b…)` trả chữ tiếng Việt `vi`, hoặc khi `lang` = "de" thì
 * lấy bản dịch admin đã nhập ở trang Bản dịch, chưa có thì bản có sẵn trong EXCEL_DE, vẫn không có thì giữ tiếng Việt
 * (tên người dùng tự đặt không có bản dịch nên giữ nguyên). Sau đó thay {0}, {1}… bằng số liệu.
 */
function excelTextFn(lang) {
  return (vi, ...args) => {
    const de = lang === "de" ? i18n.dict.get(i18nNormalize(vi)) || EXCEL_DE[vi] : null;
    return i18nFill(de || vi, args);
  };
}

/**
 * Tên sheet Excel hợp lệ từ tên nhóm: bỏ ký tự Excel không nhận (: \ / ? * [ ]), tối đa 31 ký tự, không trùng tên đã
 * dùng trong `used` (so không phân biệt hoa thường; trùng thì thêm " (2)", " (3)"…). Tên được thêm vào `used`.
 */
function excelSheetName(name, used) {
  const base = String(name || "").replace(/[:\\/?*[\]]/g, " ").replace(/\s+/g, " ").trim().slice(0, 31) || "Nhóm";
  const taken = (n) => [...used].some((u) => u.toLowerCase() === n.toLowerCase());
  let out = base;
  for (let i = 2; taken(out); i++) {
    const tail = ` (${i})`;
    out = base.slice(0, 31 - tail.length) + tail;
  }
  used.add(out);
  return out;
}

/** Khóa các cột chọn sẵn (bỏ cột thêm) của một danh sách cột Excel. */
const excelDefaultCols = (defs) => defs.filter((c) => !c.extra).map((c) => c.key);

/**
 * Xuất báo cáo ra file Excel gồm sheet Khoản thu và sheet Khoản chi. `opts`: `sheets` = khóa các sheet cần xuất,
 * `incCols` / `expCols` = khóa các cột của từng sheet (bỏ trống = đủ sheet, các cột chính), `groups` = các nhóm loại
 * xuất thành sheet riêng [{ name, inc, exp }] (mỗi nhóm một sheet tên nhóm: bảng khoản thu, bảng khoản chi cùng các cột
 * đã chọn, rồi tổng thu / chi trước thuế và chênh lệch), `lang` = "vi" / "de"
 * (ngôn ngữ của tiêu đề, tên cột, nhãn; dữ liệu người dùng như tên sản phẩm, ghi chú giữ nguyên). Mỗi số quy đổi theo
 * tỷ giá tháng của chính dòng đó (tiền xưởng / ship: tháng của ngày chi); dòng tổng cộng dùng công thức SUM để sửa số
 * trong Excel vẫn tự tính lại. Không còn sheet nào để xuất thì báo lỗi.
 */
async function exportReportExcel(r, opts = {}) {
  await loadLibs(EXPORT_LIBS.excel);
  const lang = opts.lang === "de" ? "de" : "vi";
  const t = excelTextFn(lang);
  const wb = new ExcelJS.Workbook();
  wb.creator = "Mina Store";
  wb.created = new Date();

  const argb = (hex) => "FF" + hex.replace("#", "").toUpperCase();
  const fill = (hex) => ({ type: "pattern", pattern: "solid", fgColor: { argb: argb(hex) } });
  const thin = { style: "thin", color: { argb: argb(RC.line) } };
  const border = { top: thin, left: thin, bottom: thin, right: thin };
  const moneyFmt = r.ccy === "EUR" ? '#,##0.00 "€";[Red]-#,##0.00 "€"' : '"$"#,##0.00;[Red]-"$"#,##0.00';
  const FMT = { money: moneyFmt, date: lang === "de" ? "dd.mm.yyyy" : "dd/mm/yyyy", int: "0", pctRaw: '0"%"' };
  const ALIGN = { date: "left", int: "center", pctRaw: "center" };
  const asDate = (iso) => {
    const [y, m, d] = String(iso).split("-").map(Number);
    return new Date(Date.UTC(y, m - 1, d));
  };
  const col = (n) => String.fromCharCode(64 + n);
  const want = (key) => !opts.sheets || opts.sheets.includes(key);
  const sheetName = (key) => EXCEL_SHEETS.find(([k]) => k === key)[lang === "de" ? 2 : 1];
  const usedNames = new Set();
  const incKeys = opts.incCols || excelDefaultCols(EXCEL_INCOME_COLS);
  const expKeys = opts.expCols || excelDefaultCols(EXCEL_EXPENSE_COLS);
  const incCols = EXCEL_INCOME_COLS.filter((c) => incKeys.includes(c.key));
  const expCols = EXCEL_EXPENSE_COLS.filter((c) => expKeys.includes(c.key));

  const f = r.filter || {};
  const filterText = r.filter
    ? [
        { INCOME: t("Chỉ khoản thu"), EXPENSE: t("Chỉ khoản chi") }[f.kind] || t("Tất cả giao dịch"),
        f.group ? t("Nhóm: {0}", f.group) : f.cats?.length ? t("Loại: {0}", f.cats.map((c) => t(c)).join(", ")) : "",
        f.src ? t("Nguồn: {0}", t(sourceLabel(f.src))) : "",
      ].filter(Boolean).join(" · ")
    : r.filterLabel;
  const day = (iso) => (lang === "de" ? dmy(iso).replace(/\//g, ".") : dmy(iso));
  const period = r.from || r.to ? `${day(r.from) || "…"} – ${day(r.to) || "…"}` : t("Tất cả kỳ");
  const exportedAt = new Date().toLocaleString(lang === "de" ? "de-DE" : "vi-VN",
    { hour: "2-digit", minute: "2-digit", day: "2-digit", month: "2-digit", year: "numeric" });

  /**
   * Tiêu đề 2 dòng đầu sheet: tên cửa hàng + `title` (đã dịch), rồi kỳ báo cáo, tiền tệ, `filter` (mặc định bộ lọc của
   * trang Báo cáo), thời điểm xuất.
   */
  function sheetTitle(ws, title, width, filter = filterText) {
    ws.mergeCells(1, 1, 1, width);
    const head = ws.getCell(1, 1);
    head.value = `MINA STORE — ${title}`;
    head.font = { bold: true, size: 14, color: { argb: "FFFFFFFF" } };
    head.fill = fill(RC.primary);
    head.alignment = { vertical: "middle", indent: 1 };
    ws.getRow(1).height = 30;
    ws.mergeCells(2, 1, 2, width);
    const sub = ws.getCell(2, 1);
    sub.value = [t("Kỳ báo cáo: {0}", period), t("Tiền tệ: {0}", r.ccy), filter, t("Xuất lúc {0}", exportedAt)].filter(Boolean).join("  ·  ");
    sub.font = { italic: true, size: 9, color: { argb: argb(RC.muted) } };
    sub.alignment = { indent: 1 };
  }

  /**
   * Ghi một bảng vào sheet `ws` từ dòng `headerRow`: hàng tên cột, mỗi khoản một dòng (dòng chẵn tô nền nhạt), cuối cùng
   * là dòng tổng: cột tiền / số lượng cộng bằng công thức SUM theo đúng chữ cột sau khi bỏ bớt cột, cột có `count` ghi số
   * khoản. Trả về { first, last, total } = dòng khoản đầu, dòng khoản cuối và dòng tổng.
   */
  function writeTable(ws, headerRow, cols, rows) {
    const align = (c) => ALIGN[c.fmt] || (c.fmt ? "right" : "left");
    const head = ws.getRow(headerRow);
    cols.forEach((c, i) => {
      const cell = head.getCell(i + 1);
      cell.value = lang === "de" ? c.de : c.header;
      cell.font = { bold: true, color: { argb: "FFFFFFFF" } };
      cell.fill = fill(RC.ink);
      cell.border = border;
      cell.alignment = { vertical: "middle", horizontal: align(c), wrapText: true };
    });
    head.height = 30;
    rows.forEach((row, idx) => {
      const line = ws.getRow(headerRow + 1 + idx);
      cols.forEach((c, i) => {
        const cell = line.getCell(i + 1);
        cell.value = row[c.key] === undefined ? null : row[c.key];
        cell.border = border;
        if (c.fmt) cell.numFmt = FMT[c.fmt];
        cell.alignment = { vertical: "middle", horizontal: align(c) };
        if (idx % 2 === 1) cell.fill = fill(RC.soft);
      });
    });
    const first = headerRow + 1;
    const last = headerRow + rows.length;
    const totalRow = ws.getRow(last + 1);
    cols.forEach((c, i) => {
      const cell = totalRow.getCell(i + 1);
      cell.value = c.sum ? { formula: `SUM(${col(i + 1)}${first}:${col(i + 1)}${last})` }
        : c.count ? t("{0} khoản", rows.length) : i === 0 ? t("Tổng cộng") : "";
      cell.font = { bold: true, color: { argb: argb(RC.ink) } };
      cell.fill = fill(RC.primarySoft);
      cell.border = { ...border, top: { style: "medium", color: { argb: argb(RC.primary) } } };
      if (c.fmt) cell.numFmt = FMT[c.fmt];
      cell.alignment = { horizontal: align(c) };
    });
    return { first, last, total: last + 1 };
  }

  /**
   * Sheet danh sách Khoản thu / Khoản chi chỉ gồm các cột `cols`: tiêu đề, bảng từ dòng 4 (hàng tên cột cố định khi
   * cuộn, có nút lọc).
   */
  function detailSheet(key, title, cols, rows) {
    if (!cols.length) return;
    const ws = wb.addWorksheet(excelSheetName(sheetName(key), usedNames), { views: [{ state: "frozen", ySplit: 4, showGridLines: false }] });
    cols.forEach((c, i) => { ws.getColumn(i + 1).width = c.width; });
    sheetTitle(ws, t(title), cols.length);
    const { last } = writeTable(ws, 4, cols, rows);
    ws.autoFilter = { from: "A4", to: `${col(cols.length)}${last}` };
  }

  /** Một dòng khoản thu của Excel: số tiền quy theo tỷ giá tháng của khoản (tiền xưởng / ship: tháng của ngày chi). */
  function incomeRow(x) {
    const p = pick3(x, "USD");
    const vd = (n) => toDisplay(n, r.ccy, x.incomeDate);
    const cost = costOf(x, store.allExpenses);
    const costDate = cost.items[0]?.expenseDate || x.incomeDate;
    const costBefore = cost.items.length ? toDisplay(cost.before, r.ccy, costDate) : null;
    const costAfter = cost.items.length ? toDisplay(cost.total, r.ccy, costDate) : null;
    const sub = subtotalOf(x);
    return {
      date: asDate(x.incomeDate), order: x.orderCode || "", desc: x.description,
      cat: x.categoryId == null ? "" : t(catName(INCOME_CATEGORIES, x.categoryId)),
      channel: salesChannelLabel(x.salesChannel), region: t(saleRegionLabel(x.saleRegion)), qty: Number(x.productQty) || null,
      unit: x.unitPrice != null && x.unitPrice !== "" ? vd(x.unitPrice) : null, item: itemTotalOf(x) ? vd(itemTotalOf(x).value) : null,
      discount: vd(discountOf(x)?.value || 0), subtotal: sub != null ? vd(sub) : null, ship: vd(Number(x.shippingAmount) || 0),
      before: vd(p.amount), taxPct: p.taxPercent, tax: round2(vd(p.after) - vd(p.amount)), after: vd(p.after),
      costBefore, costTax: costBefore == null ? null : round2(costAfter - costBefore), cost: costAfter,
      profit: profitIn(x, store.allExpenses, r.ccy), note: x.note || "",
      source: t(sourceLabel(x.source)), ref: x.referenceCode || "", currency: x.currency || "",
    };
  }

  /** Một dòng khoản chi của Excel, số tiền quy theo tỷ giá tháng của khoản. */
  function expenseRow(x) {
    const p = pick3(x, r.ccy);
    return {
      date: asDate(x.expenseDate), desc: x.description, cat: t(catName(EXPENSE_CATEGORIES, x.categoryId)), payee: x.recipient || "",
      scope: t(originScopeLabel(x.originScope)), method: t(paymentMethodLabel(x.paymentMethod)),
      before: p.amount, taxPct: p.taxPercent, tax: p.tax, after: p.after, note: x.note || "",
      order: x.orderCode || "", invoice: x.invoiceId || "", source: t(sourceLabel(x.source)), currency: x.currency || "",
    };
  }

  /** Các dòng khoản thu / chi xếp theo ngày tăng dần. */
  const incomeRows = (list) => [...list].sort((a, b) => a.incomeDate.localeCompare(b.incomeDate)).map(incomeRow);
  const expenseRows = (list) => [...list].sort((a, b) => a.expenseDate.localeCompare(b.expenseDate)).map(expenseRow);

  /**
   * Sheet riêng của một nhóm loại `g` = { name, inc, exp }: tên sheet là tên nhóm; dòng tiêu đề, rồi bảng khoản thu và
   * bảng khoản chi xếp chồng (mỗi bảng có dòng chú thích và dòng tổng riêng, phía không có khoản nào ghi "Không có khoản
   * nào"), cuối cùng là tổng thu / chi trước thuế và chênh lệch, tham chiếu tới dòng tổng của hai bảng để sửa số trong
   * Excel vẫn tự tính lại. Bộ lọc ở dòng 2 là tên nhóm thay cho loại đang lọc ở trang Báo cáo.
   */
  function groupSheet(g) {
    const width = Math.max(incCols.length, expCols.length, 2);
    const ws = wb.addWorksheet(excelSheetName(g.name, usedNames), { views: [{ showGridLines: false }] });
    for (let i = 0; i < width; i++) ws.getColumn(i + 1).width = Math.max(incCols[i]?.width || 0, expCols[i]?.width || 0, 14);
    const kindText = { INCOME: t("Chỉ khoản thu"), EXPENSE: t("Chỉ khoản chi") }[f.kind] || "";
    sheetTitle(ws, t("NHÓM: {0}", g.name), width, [kindText, f.src ? t("Nguồn: {0}", t(sourceLabel(f.src))) : ""].filter(Boolean).join(" · "));
    let row = 4;
    const totals = {};
    const section = (key, label, cols, rows) => {
      if (!cols.length) return;
      const cap = ws.getCell(row, 1);
      cap.value = t(label, rows.length);
      cap.font = { bold: true, size: 12, color: { argb: argb(key === "inc" ? RC.income : RC.expense) } };
      row += 1;
      if (!rows.length) {
        ws.getCell(row, 1).value = t("Không có khoản nào");
        ws.getCell(row, 1).font = { italic: true, color: { argb: argb(RC.muted) } };
        row += 2;
        totals[key] = 0;
        return;
      }
      const { total } = writeTable(ws, row, cols, rows);
      const before = cols.findIndex((c) => c.key === "before");
      if (before >= 0) totals[key] = { formula: `${col(before + 1)}${total}` };
      row = total + 2;
    };
    section("inc", "Khoản thu · {0} khoản", incCols, incomeRows(g.inc));
    section("exp", "Khoản chi · {0} khoản", expCols, expenseRows(g.exp));
    if (!("inc" in totals) || !("exp" in totals)) return;
    const ref = (v) => (typeof v === "object" ? v.formula : String(v));
    const lines = [
      ["Tổng thu trước thuế", totals.inc, RC.income],
      ["Tổng chi trước thuế", totals.exp, RC.expense],
      ["Chênh lệch (thu − chi)", { formula: `${ref(totals.inc)}-${ref(totals.exp)}` }, RC.profit],
    ];
    lines.forEach(([label, value, color], i) => {
      const name = ws.getCell(row + i, 1);
      name.value = t(label);
      name.font = { bold: true, color: { argb: argb(RC.ink) } };
      const cell = ws.getCell(row + i, 2);
      cell.value = value;
      cell.numFmt = moneyFmt;
      cell.font = { bold: true, color: { argb: argb(color) } };
      [name, cell].forEach((c) => { c.border = border; c.fill = fill(i === 2 ? RC.primarySoft : RC.soft); });
    });
  }

  if (want("inc")) detailSheet("inc", "DANH SÁCH KHOẢN THU", incCols, incomeRows(r.inc));
  if (want("exp")) detailSheet("exp", "DANH SÁCH KHOẢN CHI", expCols, expenseRows(r.exp));
  (opts.groups || []).forEach(groupSheet);

  if (!wb.worksheets.length) throw new Error("Chọn ít nhất một sheet, một nhóm (hoặc một cột) để xuất.");

  const buffer = await wb.xlsx.writeBuffer();
  downloadBlob(new Blob([buffer], { type: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" }),
    reportFileName(r, lang === "de" ? "de.xlsx" : "xlsx"));
}

// ---------------------------------------------------------------- Chữ của báo cáo PDF

/**
 * Chữ của báo cáo PDF, chia theo nhóm. Hiện PDF luôn in tiếng Việt (chưa dịch); pdfTextFn("de") vẫn tra được từ điển
 * giao diện nếu sau này cần PDF tiếng Đức. {0}, {1}… là chỗ chèn số liệu.
 */
const PDF_TEXT_GROUPS = [
  ["Đầu trang & chân trang", [
    ["shopName", "Mina Store"],
    ["tagline", "Quản lý tài chính"],
    ["title", "Báo cáo tài chính"],
    ["period", "Kỳ báo cáo {0}"],
    ["allPeriods", "Tất cả kỳ"],
    ["currency", "Tiền tệ:"],
    ["scope", "Phạm vi:"],
    ["transactions", "Giao dịch:"],
    ["txCount", "{0} thu · {1} chi"],
    ["exportedAt", "{0} · Xuất lúc {1}"],
    ["page", "Trang {0} / {1}"],
  ]],
  ["Phạm vi (bộ lọc)", [
    ["filterAll", "Tất cả giao dịch"],
    ["filterIncome", "Chỉ khoản thu"],
    ["filterExpense", "Chỉ khoản chi"],
    ["filterGroup", "Nhóm: {0}"],
    ["filterCats", "Loại: {0}"],
    ["filterSource", "Nguồn: {0}"],
    ["srcManual", "Nhập tay"],
    ["srcEtsy", "Etsy"],
    ["srcExcel", "Excel"],
    ["srcLinked", "Từ khoản thu"],
  ]],
  ["Chỉ số chính", [
    ["kpiIncome", "Tổng doanh thu"],
    ["kpiIncomeSub", "{0} khoản thu · trước thuế"],
    ["kpiExpense", "Tổng chi phí"],
    ["kpiExpenseSub", "{0} khoản chi · trước thuế"],
    ["kpiProfit", "Lợi nhuận ròng"],
    ["kpiProfitSub", "Biên lợi nhuận {0}"],
    ["kpiCount", "Số giao dịch"],
    ["kpiCountSub", "Thu và chi trong kỳ"],
    ["kpiAvg", "Doanh thu TB / khoản"],
    ["kpiAvgSub", "Giá trị trung bình mỗi khoản thu"],
    ["kpiTax", "Thuế đầu ra ước tính"],
    ["kpiTaxSub", "Tổng thuế trên các khoản thu"],
  ]],
  ["Điểm nổi bật", [
    ["hlTitle", "Điểm nổi bật"],
    ["hlProfit", "Kỳ này có lãi {0}, biên lợi nhuận {1} trên doanh thu."],
    ["hlLoss", "Kỳ này lỗ {0}: chi phí vượt doanh thu {1}."],
    ["hlBestMonth", "Tháng có doanh thu cao nhất: {0} với {1}."],
    ["hlTopIncome", "Nguồn thu chính: \"{0}\" chiếm {1} doanh thu ({2} khoản)."],
    ["hlTopExpense", "Khoản chi lớn nhất: \"{0}\" chiếm {1} tổng chi phí."],
  ]],
  ["Tiêu đề các mục", [
    ["trendTitle", "Xu hướng thu chi theo tháng"],
    ["trendSub", "Doanh thu, chi phí (cột) và lợi nhuận (đường) · {0}"],
    ["structTitle", "Cơ cấu doanh thu & chi phí"],
    ["structSub", "Tỷ trọng theo nhóm sản phẩm / loại chi"],
    ["donutIncome", "Doanh thu theo nhóm"],
    ["donutExpense", "Chi phí theo loại"],
    ["donutIncomeEmpty", "Không có khoản thu trong kỳ."],
    ["donutExpenseEmpty", "Không có khoản chi trong kỳ."],
    ["monthlyTitle", "Tổng hợp theo tháng"],
    ["incCatsTitle", "Doanh thu theo nhóm sản phẩm"],
    ["expCatsTitle", "Chi phí theo loại chi"],
    ["productsTitle", "Top sản phẩm bán chạy"],
    ["productsSub", "Xếp theo doanh thu trước thuế, gộp theo tên sản phẩm"],
    ["appendixTitle", "Phụ lục · Danh sách giao dịch"],
    ["appendixSub", "{0} giao dịch trong kỳ, sắp theo ngày"],
  ]],
  ["Cột bảng & chữ chung", [
    ["income", "Doanh thu"],
    ["expense", "Chi phí"],
    ["profit", "Lợi nhuận"],
    ["colMonth", "Tháng"],
    ["colMargin", "Biên LN"],
    ["colGroup", "Nhóm sản phẩm"],
    ["colExpCat", "Loại chi"],
    ["colCount", "Số khoản"],
    ["colShare", "Tỷ trọng"],
    ["colAmount", "Số tiền"],
    ["colProduct", "Sản phẩm"],
    ["colOrders", "Số đơn"],
    ["colQty", "SL"],
    ["colDate", "Ngày"],
    ["colType", "Loại"],
    ["colDesc", "Nội dung"],
    ["colCategory", "Danh mục"],
    ["colBefore", "Trước thuế"],
    ["colTax", "Thuế"],
    ["colAfter", "Sau thuế"],
    ["typeIncome", "Thu"],
    ["typeExpense", "Chi"],
    ["total", "Tổng cộng"],
    ["noData", "Không có dữ liệu."],
    ["noGroup", "Chưa phân nhóm"],
    ["other", "Khác ({0} loại)"],
    ["monthShort", "T{0}/{1}"],
    ["monthLong", "Tháng {0}/{1}"],
  ]],
];
/** Chữ tiếng Việt mặc định của PDF: khóa → chữ. */
const PDF_TEXT_DEFAULTS = Object.fromEntries(PDF_TEXT_GROUPS.flatMap(([, items]) => items));

/**
 * Hàm lấy chữ PDF theo ngôn ngữ `lang`: `t(key, a, b…)` trả chữ tiếng Việt của `key` (hoặc bản dịch tiếng Đức
 * trong từ điển giao diện) và thay {0}, {1}… bằng số liệu.
 */
function pdfTextFn(lang) {
  return (key, ...args) => {
    const vi = PDF_TEXT_DEFAULTS[key] || key;
    const de = lang === "de" ? i18n.dict.get(vi) : null;
    return i18nFill(de || vi, args);
  };
}

/** Pha màu hex với trắng; `keep` = phần màu gốc giữ lại (0–1). */
function tintColor(hex, keep) {
  const n = parseInt(hex.slice(1), 16);
  const mix = (c) => Math.round(255 - (255 - c) * keep).toString(16).padStart(2, "0");
  return `#${mix(n >> 16)}${mix((n >> 8) & 255)}${mix(n & 255)}`;
}

// ---------------------------------------------------------------- PDF

/**
 * Vẽ biểu đồ Chart.js ra ảnh PNG (vẽ ngoài màn hình, không hiển thị). Nhãn đã là chữ của ngôn ngữ đang in nên tắt plugin dịch giao diện để không dịch lại.
 */
function chartImage(config, width, height) {
  const holder = document.createElement("div");
  holder.style.cssText = `position:fixed;left:-10000px;top:0;width:${width}px;height:${height}px;`;
  const canvas = document.createElement("canvas");
  canvas.width = width;
  canvas.height = height;
  holder.appendChild(canvas);
  document.body.appendChild(holder);
  const chart = new Chart(canvas, {
    ...config,
    options: { ...config.options, plugins: { ...config.options?.plugins, i18n: false }, responsive: false, animation: false, devicePixelRatio: 3 },
  });
  const url = canvas.toDataURL("image/png");
  chart.destroy();
  holder.remove();
  return url;
}

/** Đọc ảnh tại `src` thành data URL để nhúng vào PDF; lỗi thì null. */
async function imageDataUrl(src) {
  try {
    const blob = await (await fetch(src)).blob();
    return await new Promise((resolve) => {
      const reader = new FileReader();
      reader.onload = () => resolve(reader.result);
      reader.onerror = () => resolve(null);
      reader.readAsDataURL(blob);
    });
  } catch {
    return null;
  }
}

/** Xuất PDF bằng ngôn ngữ `lang` (hiện luôn "vi": PDF chưa dịch). */
async function exportReportPdf(r, lang = "vi") {
  const doc = await buildReportPdf(r, lang);
  await new Promise((resolve) => pdfMake.createPdf(doc).download(reportFileName(r, lang === "de" ? "de.pdf" : "pdf"), resolve));
}

/**
 * Định nghĩa tài liệu pdfmake của báo cáo `r` bằng ngôn ngữ `lang` (chữ lấy từ PDF_TEXT_GROUPS / bản dịch).
 * Khoản thu chưa có nhóm sản phẩm được gom dưới tên NO_GROUP (tiếng Việt): đổi sang chữ của ngôn ngữ đang in. Phạm
 * vi (bộ lọc) của báo cáo ghép bằng chữ của ngôn ngữ đang in. Biểu đồ tròn tối đa 6 phần, các loại nhỏ gộp thành
 * "Khác". Phần "Điểm nổi bật" là nhận xét tự động (lãi / lỗ, biên lợi nhuận…). Bề rộng nội dung 515 (A4 595 − 2 × 40).
 */
async function buildReportPdf(r, lang) {
  await loadLibs(EXPORT_LIBS.pdf);
  if (typeof Chart === "undefined") throw new Error("Chưa tải được thư viện biểu đồ.");
  const t = pdfTextFn(lang);
  const C = RC;
  const m = (n) => fmtCcy(n, r.ccy);
  const conv = (n) => round2(n);
  const logo = await imageDataUrl("assets/mina-store-logo.jpg");
  const title = t("title");
  const shopName = t("shopName").trim();
  const tagline = t("tagline").trim();
  const [shopFirst, ...shopRest] = shopName.split(/\s+/);
  const groupName = (name) => (name === NO_GROUP ? t("noGroup") : name);
  const incCats = groupCategories(r.inc, INCOME_CATEGORIES, r.ccy).map((c) => ({ ...c, name: groupName(c.name) }));
  const expCats = groupCategories(r.exp, EXPENSE_CATEGORIES, r.ccy);
  const products = topProducts(r.inc, 10, r.ccy);
  const period = r.from || r.to ? `${dmy(r.from) || "…"} – ${dmy(r.to) || "…"}` : t("allPeriods");
  const exportedAt = new Date().toLocaleString(lang === "de" ? "de-DE" : "vi-VN",
    { hour: "2-digit", minute: "2-digit", day: "2-digit", month: "2-digit", year: "numeric" });
  const monthShort = (key, fullYear = false) => t("monthShort", Number(key.slice(5)), fullYear ? key.slice(0, 4) : key.slice(2, 4));
  const W = 515;

  const f = r.filter || {};
  const sourceText = { MANUAL: t("srcManual"), ETSY: t("srcEtsy"), EXCEL_IMPORT: t("srcExcel"), LINKED: t("srcLinked") };
  const scopeLabel = r.filter
    ? [
        { INCOME: t("filterIncome"), EXPENSE: t("filterExpense") }[f.kind] || t("filterAll"),
        f.group ? t("filterGroup", f.group) : f.cats?.length ? t("filterCats", f.cats.join(", ")) : "",
        f.src ? t("filterSource", sourceText[f.src] || f.src) : "",
      ].filter(Boolean).join(" · ")
    : r.filterLabel;

  // ---- Ảnh biểu đồ
  const tick = { font: { size: 11 }, color: "#64748B" };
  const trendImg = chartImage({
    type: "bar",
    data: {
      labels: r.monthly.length ? r.monthly.map((x) => monthShort(x.key)) : ["—"],
      datasets: [
        { type: "line", label: t("profit"), data: r.monthly.map((x) => conv(x.income - x.expense)), borderColor: C.profit, backgroundColor: C.profit, borderWidth: 2.5, pointRadius: 3.5, tension: 0.3, order: 0 },
        { label: t("income"), data: r.monthly.map((x) => conv(x.income)), backgroundColor: C.income, borderRadius: 4, barPercentage: 0.7, categoryPercentage: 0.6, order: 1 },
        { label: t("expense"), data: r.monthly.map((x) => conv(x.expense)), backgroundColor: "#F87171", borderRadius: 4, barPercentage: 0.7, categoryPercentage: 0.6, order: 1 },
      ],
    },
    options: {
      plugins: { legend: { display: false } },
      scales: {
        y: { beginAtZero: true, grid: { color: "#EEF1F5" }, border: { display: false }, ticks: { ...tick, callback: (val) => (Math.abs(val) >= 1000 ? `${(val / 1000).toFixed(1)}k` : val) } },
        x: { grid: { display: false }, border: { display: false }, ticks: tick },
      },
    },
  }, 1030, 430);
  const compact = (cats) => (cats.length > 6
    ? [...cats.slice(0, 5), { name: t("other", cats.length - 5), amount: cats.slice(5).reduce((a, c) => a + c.amount, 0), other: true }]
    : cats);
  const sliceColor = (c, i) => (c.other ? "#CBD5E1" : REPORT_PALETTE[i % REPORT_PALETTE.length]);
  const donut = (cats) => (cats.length ? chartImage({
    type: "doughnut",
    data: { labels: cats.map((c) => c.name), datasets: [{ data: cats.map((c) => c.amount), backgroundColor: cats.map(sliceColor), borderColor: "#fff", borderWidth: 3 }] },
    options: { plugins: { legend: { display: false } }, cutout: "64%" },
  }, 260, 260) : null);
  const incDonut = donut(compact(incCats));
  const expDonut = donut(compact(expCats));

  // ---- Các khối dựng sẵn
  const swatch = (color, size = 7) => ({ canvas: [{ type: "rect", x: 0, y: 1.5, w: size, h: size, r: 1.5, color }], width: size + 5 });
  const bar = (pct, color, w = 90) => ({
    canvas: [
      { type: "rect", x: 0, y: 3, w, h: 5, r: 2.5, color: "#E8ECF3" },
      { type: "rect", x: 0, y: 3, w: Math.max(2, (w * Math.min(pct, 100)) / 100), h: 5, r: 2.5, color },
    ],
  });
  const th = (text, alignment = "left") => ({ text, bold: true, color: "#FFFFFF", fontSize: 8, alignment });
  const num = (text, extra = {}) => ({ text, alignment: "right", noWrap: true, ...extra });
  const tableLayout = (hasTotal = false) => ({
    hLineWidth: (i, node) => (i === 0 || i === 1 || i === node.table.body.length ? 0 : hasTotal && i === node.table.body.length - 1 ? 1 : 0.5),
    vLineWidth: () => 0,
    hLineColor: (i, node) => (hasTotal && i === node.table.body.length - 1 ? C.primary : C.line),
    fillColor: (row, node) => (row === 0 ? C.ink : hasTotal && row === node.table.body.length - 1 ? C.primarySoft : row % 2 === 0 ? C.soft : null),
    paddingLeft: () => 7, paddingRight: () => 7, paddingTop: () => 5, paddingBottom: () => 5,
  });
  const section = (text, sub, extra = {}) => ({
    margin: [0, 18, 0, 8],
    ...extra,
    stack: [
      { columns: [{ canvas: [{ type: "rect", x: 0, y: 1, w: 3.5, h: 13, r: 1.5, color: C.primary }], width: 10 }, { text, fontSize: 12.5, bold: true, color: C.ink }] },
      sub ? { text: sub, fontSize: 8.5, color: C.muted, margin: [10, 2, 0, 0] } : "",
    ],
  });
  const kpi = (label, value, accent, sub) => ({
    table: {
      widths: ["*"],
      body: [[{
        stack: [
          { text: label.toUpperCase(), fontSize: 6.8, bold: true, color: C.muted, characterSpacing: 0.4 },
          { text: value, fontSize: 15.5, bold: true, color: accent, margin: [0, 5, 0, 3] },
          { text: sub, fontSize: 7.5, color: C.muted },
        ],
      }]],
    },
    layout: {
      hLineWidth: () => 0, vLineWidth: (i) => (i === 0 ? 3 : 0), vLineColor: () => accent,
      fillColor: () => C.soft, paddingLeft: () => 11, paddingRight: () => 8, paddingTop: () => 9, paddingBottom: () => 9,
    },
  });
  /** Chú thích biểu đồ tròn (cùng cách gộp "Khác" với biểu đồ). */
  const catLegend = (cats, total) => ({
    table: {
      widths: [10, "*", 36],
      body: compact(cats).map((c, i) => [
        swatch(sliceColor(c, i)),
        { text: c.name, fontSize: 8 },
        num(fmtPct(pctOf(c.amount, total)), { fontSize: 8, bold: true }),
      ]),
    },
    layout: { hLineWidth: () => 0, vLineWidth: () => 0, paddingLeft: () => 0, paddingRight: () => 2, paddingTop: () => 2.5, paddingBottom: () => 2.5 },
  });
  const donutBlock = (text, img, cats, total, emptyText) => ({
    width: "*",
    table: {
      widths: ["*"],
      body: [[{
        stack: [
          { text, bold: true, fontSize: 10, color: C.ink, margin: [0, 0, 0, 8] },
          img
            ? {
                columns: [
                  { width: 84, stack: [{ image: img, width: 84, height: 84 }] },
                  { width: "*", stack: [catLegend(cats, total)], margin: [10, 2, 0, 0] },
                ],
              }
            : { text: emptyText, color: C.muted, fontSize: 9, italics: true },
        ],
      }]],
    },
    layout: {
      hLineWidth: () => 1, vLineWidth: () => 1, hLineColor: () => C.line, vLineColor: () => C.line,
      paddingLeft: () => 12, paddingRight: () => 12, paddingTop: () => 10, paddingBottom: () => 10,
    },
  });
  const legendRow = (items) => ({
    table: { widths: items.flatMap(() => [8, "auto"]), body: [items.flatMap(([color, label]) => [swatch(color), { text: label, fontSize: 8, color: C.muted, margin: [0, 0, 12, 0] }])] },
    layout: { hLineWidth: () => 0, vLineWidth: () => 0, paddingLeft: () => 0, paddingRight: () => 2, paddingTop: () => 0, paddingBottom: () => 0 },
    margin: [10, 0, 0, 6],
  });
  const catTable = (cats, total, color, label) => ({
    table: {
      headerRows: 1,
      widths: ["*", 44, 100, 42, 76],
      body: [
        [th(label), th(t("colCount"), "center"), th(t("colShare")), th("%", "right"), th(t("colAmount"), "right")],
        ...cats.map((c, i) => [
          { columns: [swatch(REPORT_PALETTE[i % REPORT_PALETTE.length]), { text: c.name }] },
          { text: String(c.count), alignment: "center" },
          bar(c.pct, color),
          num(fmtPct(c.pct), { color: C.muted }),
          num(m(c.amount), { bold: true }),
        ]),
        [{ text: t("total"), bold: true }, { text: String(cats.reduce((a, c) => a + c.count, 0)), alignment: "center", bold: true }, "", num("100%", { bold: true }), num(m(total), { bold: true })],
      ],
    },
    layout: tableLayout(true),
  });

  const margin = pctOf(r.profit, r.tin);
  const insights = [r.profit >= 0
    ? t("hlProfit", m(r.profit), fmtPct(margin))
    : t("hlLoss", m(-r.profit), fmtPct(pctOf(-r.profit, r.tin || 1)))];
  if (r.monthly.length > 1) {
    const best = [...r.monthly].sort((a, b) => b.income - a.income)[0];
    insights.push(t("hlBestMonth", monthShort(best.key, true), m(best.income)));
  }
  if (incCats[0]) insights.push(t("hlTopIncome", incCats[0].name, fmtPct(incCats[0].pct), incCats[0].count));
  if (expCats[0]) insights.push(t("hlTopExpense", expCats[0].name, fmtPct(expCats[0].pct)));
  const tx = allTransactions(r);

  const empty = { text: t("noData"), color: C.muted, italics: true };

  const content = [
    // ---- Tiêu đề
    {
      columns: [
        {
          stack: [
            { text: title, fontSize: 24, bold: true, color: C.ink },
            { text: t("period", period), fontSize: 10.5, color: C.text, margin: [0, 3, 0, 0] },
          ],
        },
        {
          width: 170,
          table: {
            widths: ["*"],
            body: [[{
              stack: [
                { text: [{ text: `${t("currency")} `, color: C.muted }, { text: r.ccy, bold: true }], fontSize: 8.5 },
                { text: [{ text: `${t("scope")} `, color: C.muted }, { text: scopeLabel, bold: true }], fontSize: 8.5, margin: [0, 2, 0, 0] },
                { text: [{ text: `${t("transactions")} `, color: C.muted }, { text: t("txCount", r.inc.length, r.exp.length), bold: true }], fontSize: 8.5, margin: [0, 2, 0, 0] },
              ],
            }]],
          },
          layout: { hLineWidth: () => 0, vLineWidth: () => 0, fillColor: () => C.primarySoft, paddingLeft: () => 10, paddingRight: () => 10, paddingTop: () => 8, paddingBottom: () => 8 },
        },
      ],
      margin: [0, 0, 0, 16],
    },
    // ---- Chỉ số chính
    {
      columns: [
        kpi(t("kpiIncome"), m(r.tin), C.income, t("kpiIncomeSub", r.inc.length)),
        kpi(t("kpiExpense"), m(r.tex), C.expense, t("kpiExpenseSub", r.exp.length)),
        kpi(t("kpiProfit"), m(r.profit), r.profit >= 0 ? C.profit : C.expense, t("kpiProfitSub", fmtPct(margin))),
      ],
      columnGap: 10,
    },
    {
      columns: [
        kpi(t("kpiCount"), String(r.inc.length + r.exp.length), C.ink, t("kpiCountSub")),
        kpi(t("kpiAvg"), m(r.averageIncome), C.primary, t("kpiAvgSub")),
        kpi(t("kpiTax"), m(r.incomeTax), "#B45309", t("kpiTaxSub")),
      ],
      columnGap: 10,
      margin: [0, 10, 0, 0],
    },
    // ---- Điểm nổi bật
    {
      margin: [0, 16, 0, 0],
      table: {
        widths: ["*"],
        body: [[{
          stack: [
            { text: t("hlTitle"), bold: true, color: C.primary, fontSize: 10, margin: [0, 0, 0, 5] },
            { ul: insights.map((text) => ({ text, margin: [0, 1.5, 0, 1.5] })), fontSize: 9, color: C.text, markerColor: C.primary },
          ],
        }]],
      },
      layout: {
        hLineWidth: () => 1, vLineWidth: () => 1, hLineColor: () => tintColor(C.primary, 0.3), vLineColor: () => tintColor(C.primary, 0.3),
        fillColor: () => tintColor(C.primary, 0.025), paddingLeft: () => 12, paddingRight: () => 12, paddingTop: () => 10, paddingBottom: () => 10,
      },
    },
    // ---- Xu hướng theo tháng
    section(t("trendTitle"), t("trendSub", r.ccy)),
    legendRow([[C.income, t("income")], ["#F87171", t("expense")], [C.profit, t("profit")]]),
    { image: trendImg, width: W, height: W * 430 / 1030 },
    // ---- Cơ cấu (giữ nguyên khối, không bị tách trang)
    {
      unbreakable: true,
      stack: [
        section(t("structTitle"), t("structSub")),
        {
          columns: [
            donutBlock(t("donutIncome"), incDonut, incCats, r.tin, t("donutIncomeEmpty")),
            donutBlock(t("donutExpense"), expDonut, expCats, r.tex, t("donutExpenseEmpty")),
          ],
          columnGap: 12,
        },
      ],
    },
    // ---- Tổng hợp theo tháng
    section(t("monthlyTitle")),
    {
      table: {
        headerRows: 1,
        widths: ["*", 90, 90, 90, 60],
        body: [
          [th(t("colMonth")), th(t("income"), "right"), th(t("expense"), "right"), th(t("profit"), "right"), th(t("colMargin"), "right")],
          ...r.monthly.map((x) => {
            const p = x.income - x.expense;
            return [
              { text: t("monthLong", Number(x.key.slice(5)), x.key.slice(0, 4)) },
              num(m(x.income), { color: C.income }),
              num(m(x.expense), { color: C.expense }),
              num(m(p), { bold: true, color: p >= 0 ? C.profit : C.expense }),
              num(fmtPct(pctOf(p, x.income)), { color: C.muted }),
            ];
          }),
          [{ text: t("total"), bold: true }, num(m(r.tin), { bold: true }), num(m(r.tex), { bold: true }),
            num(m(r.profit), { bold: true, color: r.profit >= 0 ? C.profit : C.expense }), num(fmtPct(margin), { bold: true })],
        ],
      },
      layout: tableLayout(true),
    },
    section(t("incCatsTitle")),
    incCats.length ? catTable(incCats, r.tin, C.income, t("colGroup")) : empty,
    section(t("expCatsTitle")),
    expCats.length ? catTable(expCats, r.tex, C.expense, t("colExpCat")) : empty,
    section(t("productsTitle"), t("productsSub")),
    products.length ? {
      table: {
        headerRows: 1,
        widths: [22, "*", 44, 36, 80, 50],
        body: [
          [th("#", "center"), th(t("colProduct")), th(t("colOrders"), "center"), th(t("colQty"), "center"), th(t("income"), "right"), th(t("colShare"), "right")],
          ...products.map((p, i) => [
            { text: String(i + 1), alignment: "center", bold: true, color: i < 3 ? C.primary : C.muted },
            { text: p.name, bold: i < 3 },
            { text: String(p.orders), alignment: "center" },
            { text: String(p.qty || "—"), alignment: "center" },
            num(m(p.amount), { bold: true }),
            num(fmtPct(pctOf(p.amount, r.tin)), { color: C.muted }),
          ]),
        ],
      },
      layout: tableLayout(false),
    } : empty,
    // ---- Phụ lục
    section(t("appendixTitle"), t("appendixSub", tx.length), { pageBreak: "before" }),
    {
      fontSize: 7.6,
      table: {
        headerRows: 1,
        widths: [44, 24, "*", 78, 54, 26, 58],
        body: [
          [th(t("colDate")), th(t("colType"), "center"), th(t("colDesc")), th(t("colCategory")), th(t("colBefore"), "right"), th(t("colTax"), "right"), th(t("colAfter"), "right")],
          ...tx.map((row) => {
            const isIncome = row.type === "Thu";
            return [
              { text: dmy(row.date), noWrap: true },
              { text: isIncome ? t("typeIncome") : t("typeExpense"), alignment: "center", bold: true, color: isIncome ? C.income : C.expense },
              { text: row.party ? [row.desc, { text: `  ${row.party}`, color: C.muted }] : row.desc },
              { text: groupName(row.cat), color: C.text },
              num(m(row.amount)),
              num(`${row.taxPercent}%`, { color: C.muted }),
              num(`${isIncome ? "+" : "−"}${m(row.after)}`, { bold: true, color: isIncome ? C.profit : C.expense }),
            ];
          }),
        ],
      },
      layout: tableLayout(false),
    },
  ];

  return {
    pageSize: "A4",
    pageMargins: [40, 76, 40, 50],
    info: { title: `${title} ${period}${shopName ? ` — ${shopName}` : ""}`, author: shopName, subject: title },
    defaultStyle: { font: "Roboto", fontSize: 9, color: C.text, lineHeight: 1.15 },
    header: () => ({
      margin: [40, 22, 40, 0],
      stack: [
        {
          columns: [
            logo ? { image: logo, fit: [30, 30], width: 30 } : { text: "", width: 0 },
            {
              stack: [
                shopName
                  ? { text: [{ text: shopFirst, color: C.ink }, shopRest.length ? { text: ` ${shopRest.join(" ")}`, color: "#C0616B" } : ""], bold: true, fontSize: 13 }
                  : "",
                tagline ? { text: tagline, fontSize: 7.5, color: C.muted } : "",
              ],
              margin: [logo ? 8 : 0, 2, 0, 0],
            },
            {
              stack: [
                { text: title.toUpperCase(), bold: true, fontSize: 8.5, color: C.primary, characterSpacing: 1, alignment: "right" },
                { text: period, fontSize: 8, color: C.muted, alignment: "right", margin: [0, 2, 0, 0] },
              ],
              margin: [0, 3, 0, 0],
            },
          ],
        },
        { canvas: [{ type: "line", x1: 0, y1: 8, x2: W, y2: 8, lineWidth: 0.8, lineColor: C.line }] },
      ],
    }),
    footer: (page, pages) => ({
      margin: [40, 16, 40, 0],
      columns: [
        { text: t("exportedAt", shopName, exportedAt), fontSize: 7.5, color: C.muted },
        { text: t("page", page, pages), fontSize: 7.5, color: C.muted, alignment: "right" },
      ],
    }),
    content,
  };
}
