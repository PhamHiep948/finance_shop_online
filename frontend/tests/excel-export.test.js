// Test danh sách sheet / cột chọn được khi xuất Excel tùy chọn ở trang Báo cáo.
const test = require("node:test");
const assert = require("node:assert/strict");
const { loadScripts } = require("./load");

const f = loadScripts(["js/format.js", "js/pages/report-export.js"])(
  ["EXCEL_SHEETS", "EXCEL_INCOME_COLS", "EXCEL_EXPENSE_COLS", "excelDefaultCols"],
);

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
