// Test kiểm tra khoản chi: trạng thái theo các mục còn thiếu, bộ lọc "Kiểm tra" và nhãn hiện ở danh sách.
const test = require("node:test");
const assert = require("node:assert/strict");
const { loadScripts } = require("./load");

/** Nạp format.js để lấy các hàm kiểm tra khoản chi. */
function setup() {
  return loadScripts(["js/format.js"])(["checkStateOf", "checkLabels", "matchesCheck", "checkBadgeHtml", "CHECK_ITEMS", "CHECK_FILTERS"]);
}

test("đủ mục thì chờ kiểm tra, có checkedAt thì đã kiểm tra", () => {
  const x = setup();
  assert.equal(x.checkStateOf({ missingForCheck: [] }), "ready");
  assert.equal(x.checkStateOf({ missingForCheck: [], checkedAt: "2026-12-30T10:00:00" }), "checked");
});

test("thiếu ID hoặc file hóa đơn thì là chưa có hóa đơn, thiếu mục khác thì là thiếu thông tin", () => {
  const x = setup();
  assert.equal(x.checkStateOf({ missingForCheck: ["payee", "invoiceFile"] }), "noInvoice");
  assert.equal(x.checkStateOf({ missingForCheck: ["invoiceId"] }), "noInvoice");
  assert.equal(x.checkStateOf({ missingForCheck: ["payee", "originScope"] }), "missing");
});

test("tên mục thiếu theo đúng thứ tự danh sách, bỏ mã lạ", () => {
  const x = setup();
  assert.deepEqual([...x.checkLabels(["invoiceFile", "payee", "khac"])], ["Bên nhận", "File hóa đơn"]);
  assert.equal(x.CHECK_ITEMS.length, 7);
});

test("bộ lọc Thiếu thông tin gồm cả khoản chưa có hóa đơn, không gồm khoản đủ hay đã kiểm tra", () => {
  const x = setup();
  assert.equal(x.CHECK_FILTERS.map(([v]) => v).join(","), ",checked,ready,incomplete");
  const noInvoice = { missingForCheck: ["invoiceFile"] };
  const missing = { missingForCheck: ["payee"] };
  const ready = { missingForCheck: [] };
  const checked = { missingForCheck: [], checkedAt: "2026-12-30T10:00:00" };
  const pick = (f) => [noInvoice, missing, ready, checked].filter((r) => x.matchesCheck(r, f));
  assert.deepEqual(pick("incomplete"), [noInvoice, missing]);
  assert.deepEqual(pick("ready"), [ready]);
  assert.deepEqual(pick("checked"), [checked]);
  assert.equal(pick("").length, 4);
});

test("nhãn danh sách nói rõ thiếu gì", () => {
  const x = setup();
  const missing = x.checkBadgeHtml({ missingForCheck: ["payee", "originScope"] });
  assert.match(missing, /Thiếu 2 mục/);
  assert.match(missing, /Còn thiếu: Bên nhận, Phạm vi nguồn/);
  assert.match(x.checkBadgeHtml({ missingForCheck: ["invoiceId"] }), /Chưa có hóa đơn/);
  assert.match(x.checkBadgeHtml({ missingForCheck: [] }), /Chờ kiểm tra/);
  assert.match(x.checkBadgeHtml({ missingForCheck: [], checkedAt: "2026-12-30T10:00:00" }), /is-checked[^>]*>.*Đã kiểm tra/);
});
