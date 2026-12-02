// Test số liệu trang Báo cáo (và Excel / PDF) khớp với tổng ở trang Khoản thu / Khoản chi khi có tiền EUR và USD.
const test = require("node:test");
const assert = require("node:assert/strict");
const { loadScripts } = require("./load");

/** API giả: tỷ giá tháng 9, 10, 11/2026 như dữ liệu thật. */
const api = async (url) => {
  if (url === "/fx") return { eurToUsd: 1.2, usdToEur: 0.85, date: "2026-11-29", auto: true };
  if (url === "/fx/monthly") return [
    { month: "2026-09", eurToUsd: 1.1513 }, { month: "2026-10", eurToUsd: 1.1202 }, { month: "2026-11", eurToUsd: 1.121 },
  ];
  if (url === "/fx/daily") return [];
  return [];
};

/** Nạp script, nạp tỷ giá, dựng vài khoản thu / chi lưu bằng EUR và USD như backend trả về. */
async function setup() {
  const f = loadScripts(["js/format.js", "js/store.js", "js/i18n.js", "js/pages/report-export.js"], { api })(
    ["loadFx", "mapRow", "reportData", "toDisplay", "afterTaxOf", "groupCategories", "round2", "profitIn"],
  );
  await f.loadFx();
  const inc = [
    { id: 1, date: "2026-11-05", amount: 26.7, taxPercent: 8.24, amountAfterTax: 28.9, currencyCode: "EUR", categoryId: 1 },
    { id: 2, date: "2026-10-11", amount: 62.4, taxPercent: 7.24, amountAfterTax: 66.92, currencyCode: "USD", categoryId: 1 },
    { id: 3, date: "2026-11-17", amount: 52.13, taxPercent: 8.25, amountAfterTax: 56.43, currencyCode: "EUR", categoryId: 23 },
  ].map(f.mapRow("incomeDate"));
  const exp = [
    { id: 4, date: "2026-09-30", amount: 98.08, taxPercent: 0, amountAfterTax: 98.08, currencyCode: "EUR", categoryId: 6 },
    { id: 5, date: "2026-10-11", amount: 42.33, taxPercent: 0, amountAfterTax: 42.33, currencyCode: "USD", categoryId: 16 },
  ].map(f.mapRow("expenseDate"));
  return { f, inc, exp };
}

/** Tổng giống trang Khoản thu / chi: quy từng khoản theo tỷ giá ngày của nó rồi mới cộng. */
const listTotal = (f, rows, key, ccy, pick = (x) => x.amount) => rows.reduce((a, x) => a + f.toDisplay(pick(x), ccy, x[key]), 0);

for (const ccy of ["EUR", "USD"]) {
  test(`Tổng doanh thu / chi phí / thuế của Báo cáo bằng tổng ở trang danh sách (${ccy})`, async () => {
    const { f, inc, exp } = await setup();
    const r = f.reportData({ from: "", to: "", ccy, inc, exp, filterLabel: "", filter: {} });
    const tin = f.round2(listTotal(f, inc, "incomeDate", ccy));
    const tex = f.round2(listTotal(f, exp, "expenseDate", ccy));
    assert.equal(r.tin, tin);
    assert.equal(r.tex, tex);
    assert.equal(r.profit, f.round2(tin - tex));
    const tax = listTotal(f, inc, "incomeDate", ccy, f.afterTaxOf) - listTotal(f, inc, "incomeDate", ccy);
    assert.equal(r.incomeTax, f.round2(tax));
    assert.equal(f.round2(r.monthly.reduce((a, m) => a + m.income, 0)), tin);
  });
}

test("Xem bằng EUR: khoản lưu bằng EUR giữ đúng số đã nhập, không bị đổi theo tỷ giá hôm nay", async () => {
  const { f, inc, exp } = await setup();
  const r = f.reportData({ from: "", to: "", ccy: "EUR", inc, exp, filterLabel: "", filter: {} });
  assert.equal(r.tin, f.round2(26.7 + 52.13 + f.round2(62.4 / 1.1202)));
  const cats = f.groupCategories(inc, [{ id: 1, name: "US POD" }, { id: 23, name: "Hoa" }], "EUR");
  assert.equal(cats.find((c) => c.name === "Hoa").amount, 52.13);
});

test("Lợi nhuận đơn EUR có tiền xưởng USD = trước thuế − tiền xưởng đang hiện, không lệch 1 xu", async () => {
  const { f } = await setup();
  const income = f.mapRow("incomeDate")({ id: 86, date: "2026-11-06", amount: 33, taxPercent: 5.09, amountAfterTax: 34.68, currencyCode: "EUR", categoryId: 1 });
  const cost = f.mapRow("expenseDate")({ id: 123, date: "2026-11-07", amount: 22.84, taxPercent: 0, amountAfterTax: 22.84, currencyCode: "USD", categoryId: 16, linkedIncomeId: 86 });
  assert.equal(f.toDisplay(cost.amount, "EUR", cost.expenseDate), 20.37);
  assert.equal(f.profitIn(income, [cost], "EUR"), 12.63);
  assert.equal(f.profitIn(income, [cost], "USD"), f.round2(f.toDisplay(income.amount, "USD", income.incomeDate) - 22.84));
});
