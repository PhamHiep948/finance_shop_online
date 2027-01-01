// Test danh sách sheet / cột chọn được và chữ tiếng Đức khi xuất Excel ở trang Báo cáo.
const test = require("node:test");
const assert = require("node:assert/strict");
const { loadScripts } = require("./load");

const f = loadScripts(["js/format.js", "js/store.js", "js/i18n.js", "js/pages/report-export.js"], { api: async () => [] })(
  ["EXCEL_SHEETS", "EXCEL_INCOME_COLS", "EXCEL_EXPENSE_COLS", "EXCEL_DE", "excelDefaultCols", "excelTextFn", "excelSheetName", "i18n"],
);

test("Sheet cố định chỉ có Khoản thu và Khoản chi, có tên tiếng Đức", () => {
  assert.equal(f.EXCEL_SHEETS.map(([key]) => key).join(","), "inc,exp");
  for (const [, vi, de] of f.EXCEL_SHEETS) assert.ok(vi && de);
});

test("Cột chọn sẵn bỏ các cột thêm, giữ đúng thứ tự", () => {
  const keys = f.excelDefaultCols(f.EXCEL_INCOME_COLS);
  assert.equal(keys[0], "date");
  assert.ok(!keys.includes("source") && !keys.includes("ref") && !keys.includes("currency"));
  assert.equal(keys.length, f.EXCEL_INCOME_COLS.filter((c) => !c.extra).length);
});

test("Khóa cột và khóa sheet không trùng nhau", () => {
  for (const list of [f.EXCEL_INCOME_COLS, f.EXCEL_EXPENSE_COLS, f.EXCEL_SHEETS.map(([key]) => ({ key }))]) {
    const keys = list.map((c) => c.key);
    assert.equal(new Set(keys).size, keys.length);
  }
});

test("Chỉ cột số mới được cộng ở dòng tổng", () => {
  for (const c of [...f.EXCEL_INCOME_COLS, ...f.EXCEL_EXPENSE_COLS].filter((x) => x.sum)) {
    assert.ok(["money", "int"].includes(c.fmt), c.key);
  }
});

test("Mọi cột đều có tên tiếng Đức", () => {
  for (const c of [...f.EXCEL_INCOME_COLS, ...f.EXCEL_EXPENSE_COLS]) assert.ok(c.de, c.key);
});

test("Chữ Excel: tiếng Việt giữ nguyên, tiếng Đức ưu tiên bản dịch admin rồi mới đến bản có sẵn", () => {
  f.i18n.dict = new Map([["Tổng cộng", "Gesamt"]]);
  const vi = f.excelTextFn("vi");
  const de = f.excelTextFn("de");
  assert.equal(vi("{0} khoản", 3), "3 khoản");
  assert.equal(de("{0} khoản", 3), "3 Posten");
  assert.equal(de("Tổng cộng"), "Gesamt");
  assert.equal(de("Trong EU"), f.EXCEL_DE["Trong EU"]);
  assert.equal(de("Móc khóa handmade"), "Móc khóa handmade");
});

test("Tên sheet nhóm: bỏ ký tự Excel không nhận, tối đa 31 ký tự, trùng tên thì thêm số", () => {
  const used = new Set(["Khoản thu"]);
  assert.equal(f.excelSheetName("Chi phí: Etsy / Ads [2026]?", used), "Chi phí Etsy Ads 2026");
  assert.equal(f.excelSheetName("khoản thu", used), "khoản thu (2)");
  const long = f.excelSheetName("Nhóm có tên rất rất dài vượt quá giới hạn của Excel", used);
  assert.ok(long.length <= 31);
  const again = f.excelSheetName("Nhóm có tên rất rất dài vượt quá giới hạn của Excel", used);
  assert.ok(again.length <= 31 && again.endsWith(" (2)") && again !== long);
  assert.equal(f.excelSheetName("  ", used), "Nhóm");
});
