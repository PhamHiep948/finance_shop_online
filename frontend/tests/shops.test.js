// Test nhiều shop: lọc khoản theo shop đang xem, shop đã xóa thì quay về xem tất cả, nhãn shop, ô Shop trong form.
const test = require("node:test");
const assert = require("node:assert/strict");
const { loadScripts } = require("./load");

/** Nạp format.js + store.js với dữ liệu giả: 2 shop, khoản thu của shop 1, shop 2 và một khoản không thuộc shop nào. */
function setup() {
  const x = loadScripts(["js/format.js", "js/store.js"], { api: async () => [], document: { querySelector: () => null } })(
    ["store", "SHOPS", "setShop", "applyShopFilter", "viewedShop", "shopBadgeHtml", "shopOfForm"]);
  x.SHOPS.push({ id: 1, name: "Shop A", color: "#F1641E" }, { id: 2, name: "Shop B", color: "#2563EB" });
  x.store.allIncomes = [{ id: 10, shopId: 1 }, { id: 11, shopId: 2 }, { id: 12, shopId: null }];
  x.store.allExpenses = [{ id: 20, shopId: 2 }, { id: 21, shopId: null }];
  return x;
}

test("xem tất cả shop thì có mọi khoản", () => {
  const x = setup();
  x.setShop("");
  assert.deepEqual(x.store.incomes.map((r) => r.id), [10, 11, 12]);
  assert.equal(x.viewedShop(), null);
});

test("chọn một shop thì chỉ còn khoản của shop đó, cả thu lẫn chi", () => {
  const x = setup();
  x.setShop("2");
  assert.deepEqual(x.store.incomes.map((r) => r.id), [11]);
  assert.deepEqual(x.store.expenses.map((r) => r.id), [20]);
  assert.equal(x.viewedShop().name, "Shop B");
});

test("chọn Không thuộc shop thì chỉ còn khoản chưa gắn shop", () => {
  const x = setup();
  x.setShop("none");
  assert.deepEqual(x.store.incomes.map((r) => r.id), [12]);
  assert.deepEqual(x.store.expenses.map((r) => r.id), [21]);
  assert.equal(x.viewedShop(), null);
});

test("shop đang xem bị xóa thì quay về xem tất cả", () => {
  const x = setup();
  x.setShop("2");
  x.SHOPS.splice(1, 1);
  x.applyShopFilter();
  assert.equal(x.store.shop, "");
  assert.equal(x.store.incomes.length, 3);
});

test("nhãn shop chỉ hiện khi có từ 2 shop, tên shop không dịch", () => {
  const x = setup();
  assert.match(x.shopBadgeHtml(1), /translate="no">Shop A</);
  assert.equal(x.shopBadgeHtml(null), "");
  x.SHOPS.splice(1, 1);
  assert.equal(x.shopBadgeHtml(1), "");
  assert.match(x.shopBadgeHtml(1, "", true), /Shop A/);
});

test("form không có ô Shop thì giữ shop cũ; chọn để trống là không thuộc shop", () => {
  const x = setup();
  const form = (o) => ({ get: (k) => (k in o ? o[k] : null), has: (k) => k in o });
  assert.deepEqual({ ...x.shopOfForm(form({})) }, {});
  assert.deepEqual({ ...x.shopOfForm(form({ shopId: "" })) }, { shopId: null });
  assert.deepEqual({ ...x.shopOfForm(form({ shopId: "2" })) }, { shopId: 2 });
});
