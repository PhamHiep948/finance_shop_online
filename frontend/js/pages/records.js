// Trang danh sách Khoản thu (#/incomes) và Khoản chi (#/expenses): bảng, bộ lọc, panel chi tiết (sửa nhanh, tiền
// xưởng / ship, chứng từ), form thêm / sửa, hộp chọn cột, quản lý danh mục và nhập đơn Etsy.

/** Số dòng mỗi trang mặc định của bảng. */
const PAGE_SIZE = 10;
/** Số dòng mỗi trang tối đa người dùng được chọn. */
const MAX_PAGE_SIZE = 500;

/** Số dòng mỗi trang người dùng tự nhập, nhớ riêng cho khoản thu / khoản chi; chưa nhập thì 10. */
function loadPageSize(kind) {
  const n = Number(localStorage.getItem("fm_page_size_" + kind));
  return Number.isInteger(n) && n >= 1 ? Math.min(n, MAX_PAGE_SIZE) : PAGE_SIZE;
}

/** HTML một ô tổng phía trên danh sách (nhãn, giá trị, mức thay đổi); có `help` thì thêm nút "?" xem cách tính. */
function kpiCardHtml({ label, value, delta, help }) {
  const deltaCls = String(delta || "").startsWith("-") ? "down" : "up";
  return `
    <article class="card kpi">
      ${help ? helpTipHtml(label, help) : ""}
      <div class="label">${esc(label)}</div>
      <div class="value num">${esc(value)}</div>
      ${delta ? `<div class="chg ${deltaCls}">${esc(delta)}</div>` : ""}
    </article>`;
}

// ---------------------------------------------------------------- Panel bên phải (dùng chung cho chi tiết và form)

/**
 * Một dòng "nhãn | giá trị" trong panel. `value` là HTML đã escape.
 * `opts.edit`: tên trường sửa được khi nhấp đúp; `opts.required`: hiện dấu * (trường bắt buộc).
 */
function drRow(iconName, label, value, extraCls = "", opts = {}) {
  return `
    <div class="dr-row${extraCls ? ` ${extraCls}` : ""}${opts.edit ? " is-editable" : ""}"${opts.edit ? ` data-edit="${opts.edit}" title="Nhấp đúp để sửa"` : ""}>
      <span class="dr-label">${icon(iconName, 15)}<span>${label}${opts.required ? ' <span class="req">*</span>' : ""}</span></span>
      <span class="dr-value">${value}</span>
    </div>`;
}

/** Một dòng nhập liệu: nhãn bên trái, ô nhập bên phải. `control` là HTML của input/select/textarea. */
function drInput(iconName, label, control, { required = false, hint = "", cls = "" } = {}) {
  return `
    <label class="dr-row dr-input${cls ? ` ${cls}` : ""}">
      <span class="dr-label">${icon(iconName, 15)}<span>${label}${required ? ' <span class="req">*</span>' : ""}</span></span>
      <span class="dr-value">${control}${hint ? `<small class="dr-hint">${hint}</small>` : ""}</span>
    </label>`;
}

/** Dấu gạch ngang hiện thay cho ô trống. */
const dash = '<span class="muted">—</span>';
/** Chữ "Trong EU" / "Ngoài EU" có màu theo khu vực bán; không có thì gạch ngang. */
const regionText = (v) => (v ? `<span class="tag-text ${v === "IN_EU" ? "tx-eu" : "tx-out"}">${saleRegionLabel(v)}</span>` : dash);
/** Tên phạm vi nguồn của khoản chi có màu; không có thì gạch ngang. */
const scopeText = (v) => (v ? `<span class="cat-text ${catTone(Number(v) || (v === "INTERNATIONAL" ? 2 : 1))}">${esc(originScopeLabel(v))}</span>` : dash);

/**
 * Tách số đã trả (gồm thuế) thành trước thuế + thuế, như backend (LedgerEntry.BeforeTax): chỉ làm tròn một lần
 * ở số trước thuế, phần thuế = đã trả − trước thuế nên cộng lại luôn đúng số đã trả.
 */
function splitPaid(paid, pct) {
  if (paid === "" || paid == null) return { before: "", tax: "" };
  const before = round2(Number(paid) / (1 + (Number(pct) || 0) / 100));
  return { before, tax: round2(Number(paid) - before) };
}

/**
 * HTML các ô nhập tiền xưởng / tiền ship của khoản thu (dùng trong form thêm / sửa và trong panel chi tiết).
 * Số đã trả hiện đúng số và loại tiền đã lưu; khoản mới mặc định theo loại tiền đang xem.
 * Khoản chi gắn với khoản thu đã kiểm tra (đang khóa) thì chỉ hiện ghi chú, không có ô nhập nào, nên costInputOf
 * trả null và form không lưu lại tiền xưởng / ship.
 */
function costFieldsHtml(rec) {
  const inEu = rec?.saleRegion === "IN_EU";
  const linked = rec?.id ? costOf(rec, store.allExpenses).items[0] : null;
  if (linked?.checkedAt) return checkedCostNoteHtml(linked);
  const date = linked?.expenseDate || rec?.incomeDate || store.lock.today;
  const ccy = linked?.currency || store.ccy;
  const paid = linked ? linked.orig.amountAfterTax : "";
  const tax = linked ? valNum(linked.taxPercent) : inEu ? 19 : "";
  const split = splitPaid(paid, tax);
  const computed = (name, value) => `<input name="${name}" type="number" step="0.01" readonly tabindex="-1" class="is-computed" value="${esc(value)}" />`;
  return [
    drInput("euro", "Lưu bằng", currencySelectHtml("costCurrency", ccy),
      { hint: "Loại tiền của số tiền đã trả; lưu đúng số đã gõ, không quy đổi." }),
    drInput("truck", ccyLabel("Số tiền đã trả", ccy, "data-cost-ccy-label"),
      `<input name="costAmount" type="number" step="0.01" min="0" value="${esc(paid)}" placeholder="0.00" />`, { hint: "Số tiền thực trả, đã gồm thuế." }),
    drInput("percent", "% thuế trong số tiền", `<input name="costTax" type="number" step="0.01" min="0" max="100" value="${esc(tax)}" placeholder="0" />`),
    drInput("circle-dollar-sign", ccyLabel("Trước thuế", ccy, "data-cost-ccy-label"), computed("costBefore", split.before), { cls: "is-readonly", hint: "Tự tính: đã trả ÷ (1 + % thuế)." }),
    drInput("receipt", ccyLabel("Tiền thuế", ccy, "data-cost-ccy-label"), computed("costTaxAmount", split.tax), { cls: "is-readonly" }),
    drInput("tags", "Loại chi",
      `<select name="costCategory">${optionsHtml([...(linked ? [] : [["", "Tự động: Tiền xưởng (ngoài EU) / Phí ship (trong EU)"]]), ...EXPENSE_CATEGORIES.map((c) => [c.id, c.name])], linked?.categoryId)}</select>`,
      { hint: "Loại chi của khoản chi tự thêm (thêm / sửa loại chi ở trang Khoản chi)." }),
    drInput("user", "Bên nhận", `<input name="costPayee" value="${esc(linked?.recipient || "")}" placeholder="${inEu ? "Hãng vận chuyển" : "Xưởng sản xuất"}" />`),
    drInput("map-pin", "Phạm vi",
      `<select name="costScope">${optionsHtml([["", "—"], ...SCOPES.map((x) => [x.id, x.name])], linked?.originScope)}</select>`),
    drInput("hash", "ID hóa đơn", `<input name="costInvoiceId" value="${esc(linked?.invoiceId || "")}" placeholder="Mã hóa đơn xưởng / mã vận đơn" />`),
    drInput("calendar", "Ngày chi", `<input name="costDate" type="date" value="${esc(date)}" />`),
  ].join("");
}

/** Ghi chú thay cho các ô tiền xưởng / ship khi khoản chi gắn với khoản thu đã kiểm tra: phải bỏ kiểm tra ở trang Khoản chi mới sửa được. */
function checkedCostNoteHtml(linked) {
  return `
    <div class="cost-checked-note">
      ${icon("lock", 14)}
      <span>Khoản chi <span translate="no">EXP-${esc(String(linked.id).padStart(3, "0"))}</span> đã kiểm tra nên đang khóa. Muốn sửa tiền xưởng / ship, bấm "Bỏ kiểm tra" ở trang Khoản chi.</span>
      <a class="dr-link" href="#/expenses?view=${esc(linked.id)}">Mở khoản chi</a>
    </div>`;
}

/** Cập nhật ô trước thuế / tiền thuế (chỉ đọc) khi gõ số đã trả hoặc % thuế. */
function refreshCostSplit(form) {
  if (!form.elements.costBefore) return;
  const split = splitPaid(form.elements.costAmount.value, form.elements.costTax.value);
  form.elements.costBefore.value = split.before;
  form.elements.costTaxAmount.value = split.tax;
  refreshCostSummary(form, split);
}

/** Ô chọn loại tiền lưu (USD / EUR) của một khoản. */
function currencySelectHtml(name, value) {
  return `<select name="${name}" translate="no">${optionsHtml([["USD", "USD ($)"], ["EUR", "EUR (€)"]], value)}</select>`;
}

/**
 * Nhãn ô số tiền kèm loại tiền, ví dụ "Trước thuế (EUR)". Cả nhãn là một đoạn chữ (để trang Bản dịch dịch nguyên
 * câu); chọn lại ô "Lưu bằng" thì refreshCcyLabels viết lại nhãn theo loại tiền mới.
 */
function ccyLabel(text, ccy, attr = "data-ccy-label") {
  return `<span ${attr}="${esc(text)}">${esc(text)} (${ccy})</span>`;
}
/** Viết lại nhãn các ô số tiền (đánh dấu bằng thuộc tính `attr`) theo loại tiền `ccy` mới chọn. */
function refreshCcyLabels(form, attr, ccy) {
  form.querySelectorAll(`[${attr}]`).forEach((el) => { el.textContent = `${el.getAttribute(attr)} (${ccy})`; });
}

/**
 * Panel chi tiết: cập nhật ngay các dòng tóm tắt tiền xưởng / ship và lợi nhuận theo số đang gõ, chưa cần bấm Lưu.
 * Số đang gõ theo loại tiền chọn ở ô "Lưu bằng"; các dòng tóm tắt hiện theo loại tiền đang xem.
 */
function refreshCostSummary(form, split) {
  const section = form.closest(".dr-section");
  const incomeRow = section?.querySelector("[data-income-before]");
  if (!incomeRow) return;
  const { ccy } = store;
  const date = form.elements.costDate.value;
  const typed = form.elements.costCurrency.value;
  const shown = (v) => round2(toDisplay(usdOf(Number(v) || 0, typed, date), ccy, date));
  const before = shown(split.before);
  const tax = shown(split.tax);
  const set = (key, text) => { const el = section.querySelector(`[data-cost-live="${key}"]`); if (el) el.textContent = text; };
  set("before", fmtCcy(before, ccy));
  set("tax", fmtCcy(tax, ccy));
  set("after", fmtCcy(round2(before + tax), ccy));
  set("pct", pctLabel(Number(form.elements.costTax.value) || 0));
  const profit = round2(Number(incomeRow.dataset.incomeBefore) - before);
  const el = section.querySelector('[data-cost-live="profit"]');
  if (el) {
    el.textContent = fmtCcy(profit, ccy);
    el.className = profit < 0 ? "minus" : "plus";
  }
}

/** Các ô người dùng gõ được trong form tiền xưởng / tiền ship (các ô còn lại tự tính). */
const COST_DRAFT_FIELDS = ["costCurrency", "costAmount", "costTax", "costCategory", "costPayee", "costScope", "costInvoiceId", "costDate"];

/**
 * Đọc các ô tiền xưởng / tiền ship từ form thành dữ liệu gửi backend; null nếu form không có các ô này.
 * Số tiền theo loại tiền chọn ở ô "Lưu bằng"; loại chi để trống = tự chọn theo khu vực bán.
 */
function costInputOf(form) {
  if (!form.elements.costAmount) return null;
  const date = form.elements.costDate.value;
  return {
    amount: typedMoney(form.elements.costAmount.value) ?? 0,
    currencyCode: currencyOf(form.elements.costCurrency.value),
    categoryId: Number(form.elements.costCategory.value) || null,
    taxPercent: Number(form.elements.costTax.value || 0),
    invoiceId: form.elements.costInvoiceId.value.trim(),
    payee: form.elements.costPayee.value.trim(),
    originScope: form.elements.costScope.value,
    date,
  };
}

/**
 * Dòng "Lưu bằng" trong panel chi tiết. `editable` = ô chọn USD / EUR giống ô trong form (đổi là lưu ngay, các số giữ
 * nguyên, chỉ đổi loại tiền); không thì chỉ hiện chữ. Đang xem bằng loại tiền khác thì kèm số gốc theo loại tiền đã lưu.
 */
function storedCurrencyRow(rec, editable) {
  const total = rec.orig?.amountAfterTax ?? afterTaxOf(rec);
  const original = rec.currency === store.ccy ? "" : `Số gốc ${fmtCcy(total, rec.currency)} (đang xem quy đổi sang ${store.ccy}).`;
  if (!editable) {
    return drRow("euro", "Lưu bằng", `<b>${esc(rec.currency)}</b>${original ? ` <span class="muted">· ${esc(original)}</span>` : ""}`);
  }
  return drInput("euro", "Lưu bằng",
    `<select data-action="set-currency" translate="no">${optionsHtml([["USD", "USD ($)"], ["EUR", "EUR (€)"]], rec.currency)}</select>`,
    { hint: esc(original) });
}

/**
 * Ô chọn trạng thái đơn (tên trạng thái không dịch). `attrs`: thuộc tính thêm cho thẻ select (name / data-action).
 * Khoản chưa có trạng thái thì chọn sẵn trạng thái mặc định.
 */
function statusSelectHtml(attrs, value) {
  const current = value ?? defaultStatus()?.id;
  return `<select ${attrs} translate="no">${optionsHtml(ORDER_STATUSES.map((x) => [x.id, x.name]), current)}</select>`;
}

/**
 * Ô chọn shop của khoản (tên shop không dịch nhờ danh sách tên người dùng). `value` "" = không thuộc shop nào.
 */
function shopSelectHtml(attrs, value) {
  return `<select ${attrs}>${optionsHtml([["", "Không thuộc shop"], ...SHOPS.map((x) => [x.id, x.name])], value ?? "")}</select>`;
}

/** Danh sách gợi ý cho ô "Nhóm sản phẩm" (gõ tên mới được, lưu sẽ tự thêm nhóm). */
function productGroupListHtml() {
  return `<datalist id="product-groups">${INCOME_CATEGORIES.map((c) => `<option value="${esc(c.name)}"></option>`).join("")}</datalist>`;
}

/**
 * Tên nhóm sản phẩm người dùng gõ → id. Rỗng = null (chưa phân nhóm); tên chưa có thì thêm nhóm mới.
 * Trả về undefined nếu thêm nhóm lỗi (đã báo lỗi).
 */
async function resolveProductGroup(name) {
  const text = String(name || "").trim();
  if (!text) return null;
  const find = () => INCOME_CATEGORIES.find((c) => c.name.trim().toLowerCase() === text.toLowerCase())?.id;
  if (find() != null) return find();
  if (!(await addCategory("income", text))) return undefined;
  return find();
}

// ---------------------------------------------------------------- Form thêm / sửa

/** Trạng thái mở / thu gọn đã nhớ của các mục trong form (đọc từ localStorage). */
function sectionPrefs() {
  try {
    return JSON.parse(localStorage.getItem("fm_form_sections") || "{}") || {};
  } catch {
    return {};
  }
}

/** Mục có thể thu gọn trong form (kiểu "Form · Kitchen Staff  ⌄"). */
function formSectionHtml({ id, title, sub, defaultOpen, body }) {
  const p = sectionPrefs();
  const open = p[id] == null ? defaultOpen : Boolean(p[id]);
  return `
    <div class="form-section dr-accordion${open ? "" : " is-collapsed"}" data-section="${id}">
      <button type="button" class="form-section-head${open ? "" : " is-closed"}" data-action="toggle-section"
        aria-expanded="${open}" aria-controls="${id}-body">
        <span class="dr-acc-title"><b>${esc(title)}</b><span class="muted"> · ${esc(sub)}</span></span>
        <span class="section-toggle-btn" aria-hidden="true">
          <span class="section-toggle-label">${open ? "Thu gọn" : "Mở rộng"}</span>
          ${icon(open ? "chevron-up" : "chevron-down", 18)}
        </span>
      </button>
      <div class="form-section-body" id="${id}-body"><div class="dr-rows">${body}</div></div>
    </div>`;
}

/** Mở / thu gọn một mục trong form khi bấm nút ở đầu mục, và nhớ lại lựa chọn. */
function toggleFormSection(btn) {
  const section = btn.closest(".form-section");
  const id = section.dataset.section;
  const open = section.classList.contains("is-collapsed");
  section.classList.toggle("is-collapsed", !open);
  btn.classList.toggle("is-closed", !open);
  btn.setAttribute("aria-expanded", String(open));
  btn.querySelector(".section-toggle-label").textContent = open ? "Thu gọn" : "Mở rộng";
  btn.querySelector("svg").outerHTML = icon(open ? "chevron-up" : "chevron-down", 18);
  const p = sectionPrefs();
  p[id] = open;
  localStorage.setItem("fm_form_sections", JSON.stringify(p));
}

/**
 * HTML form thêm / sửa khoản thu hoặc khoản chi (`rec` = null khi thêm mới).
 * Số tiền trong form theo loại tiền chọn ở ô "Lưu bằng": khoản đã có hiện đúng số và loại tiền đã lưu,
 * khoản mới mặc định theo loại tiền đang xem.
 */
function recordFormHtml(kind, rec, animate) {
  const ccy = rec?.currency || store.ccy;
  const isIncome = kind === "income";
  const today = store.lock.today;
  const cats = isIncome ? INCOME_CATEGORIES : EXPENSE_CATEGORIES;
  const firstCat = cats[0]?.id ?? "";
  const r = rec || (isIncome
    ? { incomeDate: today, description: "", categoryId: null, amount: "", taxPercent: "", orderCode: "", saleRegion: "", productQty: "", unitPrice: "", itemTotal: "", discountAmount: "", discountCode: "", subtotal: "", shippingAmount: "", taxAmount: "", referenceCode: "", note: "" }
    : { expenseDate: today, description: "", categoryId: firstCat, amount: "", recipient: "", originScope: String(SCOPES[0]?.id ?? ""), invoiceId: "", taxPercent: "", note: "" });
  const dateName = isIncome ? "incomeDate" : "expenseDate";
  const money = (f) => (rec?.orig ? rec.orig[f] : r[f]);
  const disp = (v) => (v === 0 || v ? v : "");
  const amount = r.amount === "" ? "" : money("amount");
  const taxPercent = valNum(r.taxPercent);
  const after = amount === "" ? "" : afterTax(amount, taxPercent);
  const catOptions = optionsHtml(cats.map((c) => [c.id, c.name]), r.categoryId);
  const typeLabel = isIncome ? "Khoản thu" : "Khoản chi";
  const minDate = store.lock.enabled ? firstOpenDate() : "";
  const num = (name, value, extra = "") => `<input name="${name}" type="number" step="0.01" min="0" value="${esc(value)}" ${extra}/>`;

  const main = [
    drInput("calendar", isIncome ? "Ngày thu" : "Ngày chi",
      `<input name="${dateName}" type="date" required value="${esc(r[dateName])}"${minDate ? ` min="${minDate}"` : ""} />`,
      { required: true, hint: minDate ? `${store.lock.period === "MONTH" ? "Tháng" : "Quý"} đã khóa sổ không nhập được. Ngày sớm nhất: ${dmy(minDate)}.` : "" }),
    isIncome
      ? drInput("tags", "Nhóm sản phẩm",
          `<input name="productGroup" list="product-groups" autocomplete="off" value="${esc(r.categoryId == null ? "" : catName(cats, r.categoryId))}" placeholder="Để trống hoặc gõ tên nhóm" />${productGroupListHtml()}`,
          { hint: "Chọn nhóm có sẵn hoặc gõ tên mới (tự thêm khi lưu)." })
      : drInput("tags", "Loại chi", `<select name="categoryId">${catOptions}</select>`, { required: true }),
    isIncome && ORDER_STATUSES.length
      ? drInput("circle-check", "Trạng thái", statusSelectHtml('name="statusId"', rec?.statusId),
          { hint: rec ? "" : "Đơn mới mặc định theo trạng thái mặc định (đổi ở nút Trạng thái trên danh sách khoản thu)." })
      : "",
    SHOPS.length && r.source !== "ETSY"
      ? drInput("store", "Shop", shopSelectHtml('name="shopId"', rec ? rec.shopId : viewedShop()?.id),
          { hint: rec ? "" : "Mặc định là shop đang xem ở thanh trên cùng." })
      : "",
    drInput("file-text", isIncome ? "Tên sản phẩm" : "Nội dung",
      `<input name="description" required value="${esc(r.description)}"${isIncome ? ' placeholder="VD: Lily Flower"' : ""} />`, { required: true }),
    isIncome ? "" : drInput("user", "Bên nhận", `<input name="recipient" value="${esc(r.recipient)}" placeholder="Cửa hàng, nhà cung cấp…" />`),
    drInput("euro", "Lưu bằng", currencySelectHtml("currency", ccy),
      { hint: "Loại tiền của các số tiền trong form; lưu đúng số đã gõ, không quy đổi." }),
    drInput("circle-dollar-sign", ccyLabel("Trước thuế", ccy), `<input name="amount" type="number" step="0.01" required value="${esc(amount)}" />`, { required: true }),
    drInput("percent", "% thuế", `<input name="taxPercent" type="number" step="0.01" min="0" max="100" value="${esc(taxPercent)}" placeholder="0" />`),
    drInput("receipt", ccyLabel("Sau thuế", ccy),
      `<input name="amountAfterTax" type="number" step="0.01" readonly tabindex="-1" class="is-computed" value="${esc(after)}" />`,
      { hint: "Tự tính từ số tiền trước thuế và % thuế.", cls: "is-readonly" }),
  ].join("");

  const sections = isIncome
    ? formSectionHtml({
        id: "income-source", title: "Nguồn thu", sub: "Mã đơn, khu vực, số lượng",
        defaultOpen: !!(r.orderCode || r.saleRegion || r.productQty || r.unitPrice),
        body: [
          drInput("hash", "Mã đơn hàng", `<input name="orderCode" value="${esc(r.orderCode)}" placeholder="VD: 4154185113" />`),
          drInput("globe", "Khu vực bán", `<select name="saleRegion">${optionsHtml([["", "—"], ["IN_EU", "Trong EU"], ["OUTSIDE_EU", "Ngoài EU"]], r.saleRegion)}</select>`),
          drInput("package", "Số lượng", `<input name="productQty" type="number" min="1" step="1" value="${esc(r.productQty || "")}" />`),
          drInput("circle-dollar-sign", ccyLabel("Đơn giá", ccy), num("unitPrice", disp(money("unitPrice")), 'placeholder="5.49" ')),
        ].join(""),
      })
      + formSectionHtml({
        id: "income-fees", title: "Chi tiết phí", sub: "Giá bán, giảm giá, vận chuyển, thuế",
        defaultOpen: !!(r.itemTotal || r.discountAmount || r.discountCode || r.subtotal || r.shippingAmount || r.taxAmount),
        body: [
          drInput("circle-dollar-sign", ccyLabel("Giá bán", ccy), num("itemTotal", disp(money("itemTotal")))),
          drInput("tags", ccyLabel("Giảm giá", ccy), num("discountAmount", disp(money("discountAmount")))),
          drInput("hash", "Mã giảm giá", `<input name="discountCode" value="${esc(r.discountCode)}" placeholder="AGSALE43" translate="no" />`),
          drInput("circle-dollar-sign", ccyLabel("Thành tiền", ccy),
            `<input name="subtotal" type="number" step="0.01" readonly tabindex="-1" class="is-computed" value="${esc(rec ? disp(subtotalOf({ ...rec, ...rec.orig })) : "")}" />`,
            { hint: "Tự tính: giá bán − giảm giá.", cls: "is-readonly" }),
          drInput("truck", ccyLabel("Vận chuyển", ccy), num("shippingAmount", disp(money("shippingAmount")))),
          drInput("receipt", ccyLabel("Thuế", ccy), num("taxAmount", disp(money("taxAmount")))),
        ].join(""),
      })
      + formSectionHtml({
        id: "income-cost", title: "Tiền xưởng / Tiền ship", sub: "Tự thêm thành khoản chi gắn với khoản thu này",
        defaultOpen: true,
        body: costFieldsHtml(rec),
      })
      + formSectionHtml({
        id: "income-extra", title: "Ghi chú", sub: "Mã tham chiếu, ghi chú",
        defaultOpen: !!(r.referenceCode || r.note),
        body: [
          drInput("hash", "Mã tham chiếu", `<input name="referenceCode" value="${esc(r.referenceCode)}" />`),
          drInput("sticky-note", "Ghi chú", `<textarea name="note" rows="3">${esc(r.note)}</textarea>`, { cls: "is-multiline" }),
        ].join(""),
      })
    : formSectionHtml({
        id: "expense-detail", title: "Phạm vi & hóa đơn", sub: "Phạm vi nguồn, ID hóa đơn", defaultOpen: true,
        body: [
          drInput("map-pin", "Phạm vi nguồn",
            `<select name="originScope">${optionsHtml([["", "—"], ...SCOPES.map((x) => [x.id, x.name])], r.originScope)}</select>`,
            { hint: 'Thêm / sửa / xóa phạm vi bằng nút <b>Phạm vi</b> trên danh sách khoản chi.' }),
          drInput("hash", "ID hóa đơn", `<input name="invoiceId" value="${esc(r.invoiceId || "")}" placeholder="Không bắt buộc" />`),
        ].join(""),
      })
      + formSectionHtml({
        id: "expense-extra", title: "Ghi chú", sub: "Ghi chú khoản chi", defaultOpen: !!r.note,
        body: drInput("sticky-note", "Ghi chú", `<textarea name="note" rows="3">${esc(r.note)}</textarea>`, { cls: "is-multiline" }),
      });

  return `
    <aside class="drawer${animate ? " is-entering" : ""}" role="dialog" aria-label="${rec ? "Sửa" : "Thêm"} ${typeLabel.toLowerCase()}">
      <button class="drawer-close" type="button" aria-label="Đóng" data-action="close-form">${icon("x", 18)}</button>
      <form class="record-form drawer-form">
        <div class="drawer-nav">
          <span class="drawer-kicker">${rec ? `${icon("pencil", 14)} Cập nhật` : `${icon("plus-circle", 14)} Giao dịch mới`} <span class="muted">/ ${typeLabel}</span></span>
        </div>
        <div class="drawer-head">
          <div>
            <h2${rec ? ' translate="no"' : ""}>${rec ? esc(rec.description) : (isIncome ? "Thêm khoản thu" : "Thêm khoản chi")}</h2>
            <p class="muted">${rec ? `Sửa ${typeLabel.toLowerCase()} #${rec.id} rồi bấm Cập nhật.` : "Nhập các trường có dấu *. Chi tiết bổ sung có thể thêm sau."}</p>
          </div>
        </div>
        <div class="drawer-body">
          <section class="dr-section">
            <h4>Thông tin chính</h4>
            <div class="dr-rows">${main}</div>
          </section>
          <section class="dr-section">
            <h4>Chi tiết bổ sung</h4>
            ${sections}
          </section>
          <section class="dr-section">
            <h4>${icon("paperclip", 13)} Chứng từ đính kèm</h4>
            ${rec?.attachmentCount ? `<p class="attach-note">Khoản này đã có ${rec.attachmentCount} chứng từ (xem trong màn hình chi tiết). File chọn dưới đây sẽ được thêm vào.</p>` : ""}
            <label class="attach-drop" data-drop="form">
              ${icon("upload", 20)}
              <span><b>Chọn file</b> hoặc kéo thả vào đây · ảnh, PDF, Word, Excel · tối đa 10 MB</span>
              <input type="file" multiple accept="${ATTACH_ACCEPT}" data-upload="form" hidden />
            </label>
            <ul class="attach-pending" data-slot="pending"></ul>
          </section>
        </div>
        <div class="drawer-foot">
          <button type="button" class="btn secondary" data-action="close-form">Hủy</button>
          <button class="btn primary" type="submit">${rec ? "Cập nhật" : isIncome ? "Lưu khoản thu" : "Lưu khoản chi"}</button>
        </div>
      </form>
    </aside>`;
}

// ---------------------------------------------------------------- Chứng từ

/** Danh sách file đã chọn trong form (chưa tải lên). */
function pendingFilesHtml(files) {
  return files.map((f, i) => `
    <li>
      ${icon(f.type.startsWith("image/") ? "image" : "file", 15)}
      <span class="attach-pending-name">${esc(f.name)}</span>
      <span class="muted">${fileSize(f.size)}</span>
      <button type="button" class="icon-ghost" aria-label="Bỏ file này" data-action="pending-remove" data-index="${i}">${icon("x", 14)}</button>
    </li>`).join("");
}

/** Lưới chứng từ đã lưu trong panel chi tiết. `att` = { loading, error, items }. */
function attachmentsHtml(att, locked) {
  if (!att || att.loading) return '<div class="attach-empty">Đang tải chứng từ…</div>';
  if (att.error) return `<div class="attach-empty">${esc(att.error)}</div>`;
  if (!att.items.length) {
    return `<div class="attach-empty">${icon("paperclip", 18)}<span>${locked ? "Không có chứng từ." : "Chưa có chứng từ. Bấm <b>Tải lên</b> hoặc kéo thả file vào đây."}</span></div>`;
  }
  return `<div class="attach-grid">${att.items.map((a) => {
    const isImage = a.contentType.startsWith("image/");
    const ext = (a.originalName.match(/\.([^.]+)$/)?.[1] || "file").toUpperCase();
    const created = new Date(a.createdAt).toLocaleDateString("vi-VN");
    return `
      <div class="attach-card">
        <a class="attach-thumb" href="${attachmentUrl(a.id)}" target="_blank" rel="noopener" title="Xem chứng từ">
          ${isImage ? `<img src="${attachmentUrl(a.id)}" alt="${esc(a.originalName)}" loading="lazy" />` : `<span class="attach-ext">${esc(ext)}</span>`}
        </a>
        <div class="attach-meta">
          <span class="attach-name" title="${esc(a.originalName)}" translate="no">${esc(a.originalName)}</span>
          <span class="muted">${fileSize(a.size)} · ${created}</span>
        </div>
        <div class="attach-actions">
          <a class="icon-ghost" href="${attachmentUrl(a.id)}" target="_blank" rel="noopener" title="Xem">${icon("eye", 15)}</a>
          <a class="icon-ghost" href="${attachmentUrl(a.id, true)}" title="Tải về">${icon("download", 15)}</a>
          ${locked ? "" : `<button type="button" class="icon-ghost danger" title="Xóa" data-action="att-delete" data-id="${a.id}" data-name="${esc(a.originalName)}">${icon("trash-2", 15)}</button>`}
        </div>
      </div>`;
  }).join("")}</div>`;
}

/**
 * Chứng từ của khoản thu mà khoản chi (tiền xưởng / tiền ship) gắn vào: chỉ xem, sửa ở khoản thu.
 * `att.linked` = { incomeId, items } do loadAttachments tải kèm.
 */
function linkedAttachmentsHtml(rec, att) {
  const linked = att?.linked;
  if (!rec?.linkedIncomeId || !linked || String(linked.incomeId) !== String(rec.linkedIncomeId)) return "";
  if (!linked.items.length && !linked.error) return "";
  return `
    <div class="dr-section-head attach-linked-head">
      <h4>${icon("link", 13)} Chứng từ của khoản thu (${linked.items.length})</h4>
      <a class="btn ghost sm" href="#/incomes?view=${esc(rec.linkedIncomeId)}">${icon("external-link", 13)} Mở khoản thu</a>
    </div>
    ${attachmentsHtml(linked, true)}`;
}

// ---------------------------------------------------------------- Panel chi tiết

/**
 * HTML panel chi tiết một khoản. `att` = chứng từ đính kèm; `nav` = { index, total } để hiện nút Trước / Sau
 * trong danh sách đang lọc. Nhấp đúp vào một dòng để sửa nhanh (không sửa được khoản Etsy, trừ nhóm sản phẩm,
 * và khoản thuộc kỳ đã khóa sổ). Số tiền hiện theo loại tiền đang xem; dòng tổng kèm số quy sang loại tiền còn lại.
 */
function recordDetailHtml(kind, rec, att, nav, animate) {
  const isIncome = kind === "income";
  const close = `<button class="drawer-close" type="button" aria-label="Đóng" data-action="close-view">${icon("x", 18)}</button>`;
  if (!rec) {
    return `
      <aside class="drawer" role="dialog">
        ${close}
        <div class="drawer-head"><div><h2>Không tìm thấy bản ghi</h2><p class="muted">Khoản này có thể đã bị xóa.</p></div></div>
      </aside>`;
  }
  const date = rec[isIncome ? "incomeDate" : "expenseDate"];
  const locked = isLocked(date);
  const st = recStatus(kind, rec);
  const cats = isIncome ? INCOME_CATEGORIES : EXPENSE_CATEGORIES;
  const catLabel = esc(rec.categoryId == null ? NO_GROUP : catName(cats, rec.categoryId));
  const amount = Number(rec.amount) || 0;
  const taxAmt = round2(afterTaxOf(rec) - amount);
  const total = afterTaxOf(rec);
  const item = itemTotalOf(rec);
  const discInfo = discountOf(rec);
  const disc = discInfo?.value || 0;
  const autoTag = (x) => (x?.auto ? ` <span class="muted" title="${AUTO_MONEY_TITLE}">(tự tính)</span>` : "");
  const subtotal = isIncome ? subtotalOf(rec) : null;
  const ship = Number(rec.shippingAmount) || 0;
  const code = isIncome ? rec.orderCode || rec.referenceCode || `IN-${String(rec.id).padStart(3, "0")}` : `EXP-${String(rec.id).padStart(3, "0")}`;
  const when = (v) => (v ? new Date(v).toLocaleString("vi-VN", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" }) : "—");
  const checked = !isIncome && Boolean(rec.checkedAt);
  const frozen = locked || checked;
  const lockedTitle = locked ? ` title="${esc(lockMessage(date))}" disabled` : checked ? ` title="${esc(CHECKED_READONLY)}" disabled` : "";
  const fromEtsy = isEtsyLocked(rec);
  const editTitle = frozen ? lockedTitle : fromEtsy ? ` title="${esc(ETSY_READONLY)}" disabled` : "";

  const canEdit = !frozen && !fromEtsy;
  const ed = (field, required = false) => ({ edit: canEdit ? field : "", required });
  const edGroup = { edit: !frozen ? "categoryId" : "" };
  const edMoney = (field, required = false) => ({ edit: !frozen ? field : "", required });
  const basic = isIncome
    ? [
        drRow("file-text", "Tên sản phẩm", `<span translate="no">${esc(rec.description)}</span>`, "", ed("description", true)),
        drRow("calendar", "Ngày thu", esc(dmy(date)), "", ed("date", true)),
        drRow("tags", "Nhóm sản phẩm", rec.categoryId == null
          ? `<span class="muted">${NO_GROUP}</span>`
          : `<span class="badge record-list-label ${catTone(rec.categoryId)}">${catLabel}</span>`, "", edGroup),
        drRow("hash", "Mã đơn", rec.orderCode ? orderCodeHtml(rec.orderCode, rec.salesChannel === "ETSY_STORE") : dash, "", ed("orderCode")),
        drRow("store", "Kênh bán", esc(salesChannelLabel(rec.salesChannel))),
        drRow("globe", "Khu vực", regionText(rec.saleRegion), "", ed("saleRegion")),
        drRow("package", "Số lượng", esc(rec.productQty || "—"), "", ed("productQty")),
        drRow("hash", "Mã tham chiếu", rec.referenceCode ? `<span class="cell-code">${esc(rec.referenceCode)}</span>` : dash, "", ed("referenceCode")),
        drRow("sticky-note", "Ghi chú", rec.note ? `<span translate="no">${esc(rec.note)}</span>` : dash, "is-multiline", ed("note")),
      ]
    : [
        drRow("file-text", "Nội dung", `<span translate="no">${esc(rec.description)}</span>`, "", ed("description", true)),
        drRow("calendar", "Ngày chi", esc(dmy(date)), "", ed("date", true)),
        drRow("tags", "Loại chi", `<span class="cat-text ${catTone(rec.categoryId)}">${catLabel}</span>`, "", ed("categoryId", true)),
        drRow("user", "Bên nhận", `<span translate="no">${esc(rec.recipient || "—")}</span>`, "", ed("recipient")),
        drRow("map-pin", "Phạm vi", scopeText(rec.originScope), "", ed("originScope")),
        drRow("hash", "ID hóa đơn", rec.invoiceId ? `<span class="cell-code">${esc(rec.invoiceId)}</span>` : dash, "", ed("invoiceId")),
        rec.linkedIncomeId ? drRow("link", "Của khoản thu", (() => {
          const inc = store.allIncomes.find((x) => String(x.id) === String(rec.linkedIncomeId));
          return inc
            ? `<a class="dr-link" href="#/incomes?view=${inc.id}" translate="no">${esc(inc.description)}</a>${inc.orderCode ? ` <span class="muted" translate="no">· ${esc(inc.orderCode)}</span>` : ""}`
            : '<span class="muted">Khoản thu đã bị xóa</span>';
        })()) : "",
        drRow("credit-card", "Phương thức", esc(paymentMethodLabel(rec.paymentMethod))),
        drRow("sticky-note", "Ghi chú", rec.note ? `<span translate="no">${esc(rec.note)}</span>` : dash, "is-multiline", ed("note")),
      ];

  const other = store.ccy === "EUR" ? "USD" : "EUR";
  const money2 = (v) => esc(money(v, store.ccy, date));
  const finance = isIncome
    ? [
        storedCurrencyRow(rec, !locked),
        drRow("circle-dollar-sign", "Giá bán", item ? `${money2(item.value)}${autoTag(item)}` : dash, "", edMoney("itemTotal")),
        drRow("tags", "Giảm giá", disc ? `<span class="minus">− ${money2(disc)}</span>${rec.discountCode ? ` <span class="muted" translate="no">(${esc(rec.discountCode)})</span>` : ""}${autoTag(discInfo)}` : dash, "", edMoney("discountAmount")),
        drRow("circle-dollar-sign", "Thành tiền", subtotal != null ? `${money2(subtotal)} <span class="muted">(giá bán − giảm giá)</span>` : dash),
        drRow("truck", "Vận chuyển", ship ? money2(ship) : dash, "", edMoney("shippingAmount")),
        drRow("circle-dollar-sign", "Trước thuế", money2(amount), "", edMoney("amount", true)),
        drRow("percent", `Thuế (${pctLabel(rec.taxPercent)})`, money2(taxAmt), "", edMoney("taxPercent")),
        drRow("receipt", "Tổng thu", `<b class="plus">${money2(total)}</b> <span class="muted">≈ ${esc(money(total, other, date))}</span>`, "is-total income"),
      ]
    : [
        storedCurrencyRow(rec, !frozen),
        drRow("circle-dollar-sign", "Trước thuế", money2(amount), "", edMoney("amount", true)),
        drRow("percent", `Thuế (${pctLabel(rec.taxPercent)})`, money2(taxAmt), "", edMoney("taxPercent")),
        drRow("receipt", "Tổng thanh toán", `<b class="minus">${money2(total)}</b> <span class="muted">≈ ${esc(money(total, other, date))}</span>`, "is-total expense"),
      ];

  return `
    <aside class="drawer${animate ? " is-entering" : ""}" role="dialog" aria-label="Chi tiết ${isIncome ? "khoản thu" : "khoản chi"}">
      ${close}
      <div class="drawer-nav">
        <button type="button" class="drawer-nav-btn" data-action="view-prev"${nav.index <= 0 ? " disabled" : ""}>${icon("arrow-left", 16)} Trước</button>
        <span class="drawer-pos muted">${nav.index >= 0 ? `${nav.index + 1} / ${nav.total}` : ""}</span>
        <button type="button" class="drawer-nav-btn" data-action="view-next"${nav.index < 0 || nav.index >= nav.total - 1 ? " disabled" : ""}>Sau ${icon("arrow-right", 16)}</button>
      </div>
      <div class="drawer-head">
        <div class="drawer-title">
          <h2 translate="no">${esc(rec.description)}</h2>
          <p class="muted">${isIncome ? "Khoản thu" : "Khoản chi"} · <span class="dr-link">${catLabel}</span> · <span translate="no">${esc(code)}</span></p>
        </div>
        <div class="drawer-actions">
          <a class="dr-icon-btn" href="#/history?type=${rec.kind}&id=${rec.id}" title="Lịch sử chỉnh sửa">${icon("history", 16)}</a>
          <button class="dr-icon-btn danger" type="button" data-action="delete"${frozen ? lockedTitle : ' title="Xóa (chuyển vào thùng rác)"'}>${icon("trash-2", 16)}</button>
          ${isIncome ? "" : checkButtonHtml(rec, when)}
          ${checked ? "" : `<button class="btn dr-main-btn" type="button" data-action="edit"${editTitle}>${icon(locked || fromEtsy ? "lock" : "pencil", 15)} ${locked ? "Đã khóa" : fromEtsy ? "Không sửa được" : "Sửa"}</button>`}
        </div>
      </div>
      <div class="drawer-body">
        <section class="dr-section">
          <h4>Trạng thái</h4>
          <div class="dr-rows">
            ${isIncome && ORDER_STATUSES.length
              ? drInput("circle-check", "Trạng thái",
                  `<span class="status-pick">${statusBadgeHtml(st)}${statusSelectHtml('data-action="set-status" aria-label="Đổi trạng thái"', rec.statusId)}</span>`,
                  { hint: "Tự chọn, không lấy từ Etsy; đổi được cả khi đã khóa sổ." })
              : drRow("circle-check", "Trạng thái", isIncome ? statusBadgeHtml(st) || dash : checkBadgeHtml(rec))}
            ${SHOPS.length ? drRow("store", "Shop", shopBadgeHtml(rec.shopId, "", true) || '<span class="muted">Không thuộc shop</span>') : ""}
            ${store.lock.enabled ? drRow(locked ? "lock" : "lock-open", "Khóa sổ", locked
              ? `<span class="lock-text locked">Đã khóa sổ ${esc(periodName(date).toLowerCase())}</span>`
              : `<span class="lock-text open">Đang mở · sửa được đến hết ${esc(dmy(lastEditableDay(date)))}</span>`) : ""}
            ${fromEtsy ? drRow("store", "Nguồn", '<span class="lock-text locked">Nhập từ Etsy · chỉ sửa được nhóm sản phẩm, trạng thái, số tiền, loại tiền và tiền xưởng / ship; shop giữ theo shop đã đồng bộ</span>') : ""}
            ${isEtsyAds(rec) ? drRow("store", "Nguồn", '<span class="lock-text open">Phí quảng cáo nhập từ Etsy · sửa được, Lịch sử giữ số Etsy ban đầu</span>') : ""}
            ${drRow("clock", "Tạo lúc", esc(when(rec.createdAt)))}
            ${rec.updatedAt && rec.updatedAt !== rec.createdAt ? drRow("pencil", "Cập nhật", esc(when(rec.updatedAt))) : ""}
          </div>
        </section>
        ${isIncome ? "" : checkSectionHtml(rec, when)}
        <section class="dr-section">
          <h4>Thông tin chi tiết</h4>
          <p class="dr-edit-hint muted">${canEdit ? "Nhấp đúp vào ô để sửa nhanh · " : isIncome && !locked ? "Nhấp đúp vào nhóm sản phẩm hoặc số tiền để sửa · " : ""}<span class="req">*</span> là trường bắt buộc</p>
          <div class="dr-rows">${basic.join("")}</div>
        </section>
        <section class="dr-section">
          <h4>Chi tiết tài chính</h4>
          <div class="dr-rows">${finance.join("")}</div>
          <p class="dr-foot-note muted">${hasDailyRate(date)
            ? `Tỷ giá quy đổi ngày ${esc(dmy(date))}: 1 EUR = ${fmtRate(eurToUsdOn(date))} USD (tự nhập riêng ngày này)`
            : `Tỷ giá quy đổi tháng ${esc(String(date).slice(5, 7))}/${esc(String(date).slice(0, 4))}: 1 EUR = ${fmtRate(eurToUsdOn(date))} USD
            ${hasMonthlyRate(date) ? "(tự nhập)" : `(chưa nhập tỷ giá tháng này, đang dùng mặc định 1 · <a class="dr-link" href="#/fx">Nhập tỷ giá</a>)`}`}</p>
        </section>
        ${isIncome ? costSectionHtml(rec) : ""}
        <section class="dr-section dr-attach"${frozen ? "" : ' data-drop="detail"'}>
          <div class="dr-section-head">
            <h4>${icon("paperclip", 13)} Chứng từ đính kèm${att?.items?.length ? ` (${att.items.length})` : ""}</h4>
            ${frozen ? "" : `
              <label class="btn secondary sm attach-upload-btn">
                ${icon("upload", 14)} Tải lên
                <input type="file" multiple accept="${ATTACH_ACCEPT}" data-upload="detail" hidden />
              </label>`}
          </div>
          <div data-slot="attachments">${attachmentsHtml(att, frozen)}</div>
          ${linkedAttachmentsHtml(rec, att)}
        </section>
      </div>
    </aside>`;
}

/**
 * Nút kiểm tra ở đầu panel chi tiết khoản chi, cạnh nút Sửa: chưa kiểm tra thì là "Đánh dấu kiểm tra" (chỉ bấm được khi
 * đủ mục, rê chuột thấy mục còn thiếu); đã kiểm tra thì thay chỗ nút Sửa bằng "Bỏ kiểm tra". Bấm một lần là đổi ngay, không
 * hỏi lại (đổi qua lại nhanh; mỗi lần đổi đều ghi lịch sử).
 * Đánh dấu / bỏ được cả khi kỳ đã khóa sổ. `when` = hàm định dạng ngày giờ của panel.
 */
function checkButtonHtml(rec, when) {
  if (rec.checkedAt) {
    return `<button class="btn dr-main-btn dr-uncheck-btn" type="button" data-action="uncheck" title="${esc(`Đã kiểm tra lúc ${when(rec.checkedAt)}. Bấm để bỏ kiểm tra và sửa lại.`)}">${icon("lock-open", 15)} Bỏ kiểm tra</button>`;
  }
  const missing = rec.missingForCheck || [];
  const title = missing.length ? `Còn thiếu: ${checkLabels(missing).join(", ")}` : "Đủ thông tin. Đánh dấu xong khoản chi sẽ bị khóa.";
  return `<button class="btn dr-main-btn dr-check-btn" type="button" data-action="check" title="${esc(title)}"${missing.length ? " disabled" : ""}>${icon("circle-check", 15)} Đánh dấu kiểm tra</button>`;
}

/**
 * Mục "Kiểm tra" trong panel chi tiết khoản chi: danh sách các mục cần có (✓ đã có / ✗ còn thiếu) và dòng nhắc trạng
 * thái; nút đánh dấu / bỏ kiểm tra nằm ở đầu panel (checkButtonHtml). `when` = hàm định dạng ngày giờ của panel.
 */
function checkSectionHtml(rec, when) {
  const missing = rec.missingForCheck || [];
  const checked = Boolean(rec.checkedAt);
  const items = CHECK_ITEMS.map(([code, label]) => {
    const ok = !missing.includes(code);
    return `<li class="check-item ${ok ? "is-ok" : "is-missing"}">${icon(ok ? "check" : "x", 13)}<span>${esc(label)}</span>${ok ? "" : '<span class="check-item-note">còn thiếu</span>'}</li>`;
  }).join("");
  const foot = checked
    ? `Đã kiểm tra lúc ${esc(when(rec.checkedAt))}. Khoản chi đang khóa: muốn sửa, xóa hay đổi chứng từ thì bấm <b>Bỏ kiểm tra</b> ở trên.`
    : missing.length
      ? `Nhập đủ ${missing.length} mục còn thiếu rồi mới bấm <b>Đánh dấu kiểm tra</b> ở trên được.`
      : "Đủ thông tin. Bấm <b>Đánh dấu kiểm tra</b> ở trên; đánh dấu xong khoản chi sẽ bị khóa.";
  return `
    <section class="dr-section dr-check">
      <h4>${icon("clipboard-list", 13)} Kiểm tra</h4>
      <ul class="check-list">${items}</ul>
      <p class="check-foot muted">${foot}</p>
    </section>`;
}

/**
 * Mục "Tiền xưởng / Tiền ship" trong panel chi tiết khoản thu: sửa được ngay, kể cả đơn nhập từ Etsy.
 * Số tiền quy đổi một lần từ tổng USD (không cộng các số đã làm tròn) để hạn chế sai số.
 * Lợi nhuận = trước thuế của đơn − tiền xưởng (ngoài EU) / tiền ship (trong EU) trước thuế, như file Excel.
 */
function costSectionHtml(rec) {
  const cost = costOf(rec, store.allExpenses);
  const linked = cost.items[0];
  const kindLabel = costKindLabel(rec);
  const date = rec.incomeDate;
  const m = (v) => esc(money(v, store.ccy, date));
  const before = toDisplay(cost.before, store.ccy, linked?.expenseDate || date);
  const after = toDisplay(cost.total, store.ccy, linked?.expenseDate || date);
  const profit = profitIn(rec, store.allExpenses, store.ccy);
  return `
    <section class="dr-section">
      <div class="dr-section-head">
        <h4>${icon("truck", 13)} Tiền xưởng / Tiền ship</h4>
        ${linked ? `<a class="btn ghost sm" href="#/expenses?view=${linked.id}">${icon("external-link", 13)} Xem khoản chi</a>` : ""}
      </div>
      ${linked ? `<div class="dr-rows">
        ${drRow("circle-dollar-sign", `${kindLabel} trước thuế`, `<span data-cost-live="before">${esc(fmtCcy(before, store.ccy))}</span>`)}
        ${drRow("percent", `Thuế (<span data-cost-live="pct">${pctLabel(linked.taxPercent)}</span>)`, `<span data-cost-live="tax">${esc(fmtCcy(round2(after - before), store.ccy))}</span>`)}
        ${drRow("receipt", `${kindLabel} sau thuế`, `<b class="minus" data-cost-live="after">${esc(fmtCcy(after, store.ccy))}</b>`)}
      </div>` : ""}
      <div class="dr-rows" data-income-before="${esc(toDisplay(rec.amount, store.ccy, date))}">
        ${drRow("trending-up", "Lợi nhuận", `<b class="${profit < 0 ? "minus" : "plus"}" data-cost-live="profit">${esc(fmtCcy(profit, store.ccy))}</b>
          <span class="muted">= trước thuế − ${kindLabel.toLowerCase()} trước thuế</span>`, "is-total income")}
      </div>
      ${linked?.checkedAt ? checkedCostNoteHtml(linked) : `<form class="cost-form" data-form="cost">
        <div class="dr-rows">${costFieldsHtml(rec)}</div>
        <div class="cost-form-foot">
          <button class="btn primary sm" type="submit">${icon("check", 14)} Lưu</button>
        </div>
      </form>`}
    </section>`;
}

// ---------------------------------------------------------------- Trang danh sách

/** Tạo trang danh sách khoản thu (`kind` = "income") hoặc khoản chi ("expense"): bảng, bộ lọc, form, panel chi tiết, Etsy. */
function createRecordsPage(kind) {
  const isIncome = kind === "income";
  const basePath = isIncome ? "/incomes" : "/expenses";
  const dateKey = isIncome ? "incomeDate" : "expenseDate";
  const defsById = Object.fromEntries(colDefs(kind).map((c) => [c.id, c]));
  let s = null;

  /** Danh sách khoản của trang này. */
  const list = () => (isIncome ? store.incomes : store.expenses);
  /** Danh mục của trang này: nhóm sản phẩm (khoản thu) hoặc loại chi (khoản chi). */
  const cats = () => (isIncome ? INCOME_CATEGORIES : EXPENSE_CATEGORIES);

  /**
   * Danh sách khoản theo bộ lọc và ô tìm kiếm đang chọn, mới nhất trước.
   * Khoản thu tìm được cả theo ID hóa đơn của tiền xưởng / tiền ship gắn với nó (lưu ở khoản chi).
   */
  function filtered() {
    const qq = s.q.toLowerCase().trim();
    const costIds = {};
    if (isIncome && qq) {
      store.allExpenses.forEach((x) => {
        if (x.linkedIncomeId != null && x.invoiceId) costIds[x.linkedIncomeId] = `${costIds[x.linkedIncomeId] || ""} ${x.invoiceId}`;
      });
    }
    return list().filter((r) => {
      const text = isIncome
        ? `${r.description} ${r.referenceCode || ""} ${r.orderCode || ""} ${costIds[r.id] || ""}`
        : `${r.description} ${r.recipient || ""} ${r.invoiceId || ""} ${r.orderCode || ""}`;
      const date = r[dateKey];
      return (
        (!qq || text.toLowerCase().includes(qq)) &&
        (!s.cats.length || s.cats.includes(r.categoryId == null ? "none" : String(r.categoryId))) &&
        (!s.src || r.source === s.src) &&
        (!s.region || r.saleRegion === s.region) &&
        (!s.status || String(r.statusId) === s.status) &&
        (!s.origin || r.originScope === s.origin) &&
        (isIncome || matchesCheck(r, s.check)) &&
        (!s.from || date >= s.from) &&
        (!s.to || date <= s.to)
      );
    }).sort((a, b) => String(b[dateKey]).localeCompare(String(a[dateKey])) || b.id - a.id);
  }

  /**
   * Các ô tổng theo đúng danh sách đang lọc (khoảng ngày, loại, nguồn, tìm kiếm…).
   * Từng khoản quy theo tỷ giá ngày / tháng của nó rồi mới cộng; lợi nhuận mỗi đơn = trước thuế − tiền xưởng / ship
   * trước thuế đã quy đổi (profitIn), nên tổng lợi nhuận khớp hai ô bên cạnh (giống file Excel).
   */
  function kpis() {
    const { ccy } = store;
    const rows = filtered();
    const total = (pick) => rows.reduce((t, x) => t + toDisplay(pick(x), ccy, x[dateKey]), 0);
    const fmt = (v) => fmtCcy(v, ccy);
    const period = s.from || s.to
      ? `${s.from ? dmy(s.from) : "…"} → ${s.to ? dmy(s.to) : "…"}`
      : "Toàn bộ thời gian";
    const before = total((x) => x.amount);
    const after = total(afterTaxOf);
    const profit = isIncome ? round2(rows.reduce((t, x) => t + profitIn(x, store.allExpenses, ccy), 0)) : 0;
    const name = isIncome ? "khoản thu" : "khoản chi";
    const filterNote = `Tính trên các ${name} đang hiện theo bộ lọc (khoảng ngày, loại, nguồn, ô tìm kiếm).`;
    const fxNote = ccy === "EUR"
      ? "Khoản lưu bằng USD được quy sang EUR theo tỷ giá ngày / tháng của chính khoản đó rồi mới cộng; khoản lưu bằng EUR giữ nguyên số."
      : "Khoản lưu bằng EUR được quy sang USD theo tỷ giá ngày / tháng của chính khoản đó rồi mới cộng; khoản lưu bằng USD giữ nguyên số.";
    const countHelp = [`Đếm số ${name} trong danh sách: ${rows.length}.`, filterNote];
    const beforeHelp = [`Cộng cột Trước thuế của ${rows.length} ${name} = ${fmt(before)}.`, fxNote, filterNote];
    const afterHelp = [
      `Cộng cột Sau thuế của ${rows.length} ${name} = ${fmt(after)}.`,
      `Thuế = Sau thuế − Trước thuế = ${fmt(after)} − ${fmt(before)} = ${fmt(after - before)}.`,
      fxNote,
    ];
    return isIncome
      ? [
          { label: "Số đơn hàng", value: String(rows.length), delta: period, help: countHelp },
          { label: "Tổng doanh thu (trước thuế)", value: fmt(before), delta: period, help: beforeHelp },
          { label: "Tổng sau thuế", value: fmt(after), delta: `Thuế: ${fmt(after - before)}`, help: afterHelp },
          {
            label: "Lợi nhuận", value: fmt(profit), delta: "Trước thuế − xưởng / ship trước thuế", help: [
              "Mỗi đơn: Trước thuế − tiền xưởng / tiền ship trước thuế gắn với đơn đó, rồi cộng tất cả các đơn.",
              `= ${fmt(before)} − ${fmt(before - profit)} = ${fmt(profit)}.`,
              "Chỉ trừ tiền xưởng / ship của từng đơn; các khoản chi khác (quảng cáo, phí Etsy, nguyên liệu…) không trừ ở đây mà trừ trong Lợi nhuận ròng ở trang Báo cáo.",
            ],
          },
        ]
      : [
          { label: "Số khoản chi", value: String(rows.length), delta: period, help: countHelp },
          { label: "Tổng chi phí (trước thuế)", value: fmt(before), delta: period, help: beforeHelp },
          { label: "Tổng sau thuế", value: fmt(after), delta: `Thuế: ${fmt(after - before)}`, help: afterHelp },
        ];
  }

  /** HTML ô tiêu đề của cột `id` (cột số tiền canh phải). */
  function headerCell(id) {
    const numeric = ["qty", "amount", "taxPercent", "afterTax", "item", "discount", "subtotal", "ship", "tax", "fx", "costBefore", "costTax", "cost", "profit"].includes(id);
    return `<th data-col="${id}"${numeric ? ' class="amount"' : ""}>${esc(defsById[id]?.label)}</th>`;
  }

  /**
   * HTML một ô của bảng (cột `id`, dòng `r`). Số tiền quy đổi theo tỷ giá tháng của chính dòng đó.
   * Cột tiền xưởng / ship: thuế = sau thuế − trước thuế (đã quy đổi) để 3 cột luôn khớp nhau.
   */
  function bodyCell(id, r) {
    const { ccy } = store;
    const srcCls = r.source === "ETSY" ? "src-etsy" : r.source === "EXCEL_IMPORT" ? "src-excel" : "src-manual";
    const sign = isIncome ? "plus" : "minus";
    const date = r[dateKey];
    const m = (v) => money(v, ccy, date);
    switch (id) {
      case "date": return `<td><span class="cell-date">${esc(dmy(r[dateKey]))}</span></td>`;
      case "product": return `
        <td>
          <div class="cell-product-wrap">
            <button type="button" class="cell-link cell-product-name" translate="no">${esc(r.description)}</button>
            <div class="cell-tags">
            ${isIncome ? statusBadgeHtml(recStatus(kind, r), "cell-status-badge") : checkBadgeHtml(r, "cell-status-badge")}
            ${shopBadgeHtml(r.shopId, "cell-status-badge")}
            ${r.attachmentCount ? `<span class="cell-attach" title="${r.attachmentCount} chứng từ">${icon("paperclip", 12)}${r.attachmentCount}</span>` : ""}
            ${r.source === "ETSY" ? `<span class="cell-src-etsy" title="${isEtsyAds(r) ? "Phí quảng cáo nhập từ Etsy · sửa được" : "Nhập từ Etsy · chỉ xem / xóa"}">Etsy</span>` : ""}
            ${r.linkedIncomeId ? '<span class="cell-src-linked" title="Tiền xưởng / tiền ship nhập từ khoản thu">Từ khoản thu</span>' : ""}
            ${isLocked(r[dateKey]) ? `<span class="cell-lock" title="${esc(lockMessage(r[dateKey]))}">${icon("lock", 12)}</span>` : ""}
            </div>
          </div>
        </td>`;
      case "category": return isIncome
        ? (r.categoryId == null ? `<td>${dash}</td>` : `<td><span class="badge record-list-label ${catTone(r.categoryId)}">${esc(catName(cats(), r.categoryId))}</span></td>`)
        : `<td><span class="cat-text ${catTone(r.categoryId)}">${esc(catName(cats(), r.categoryId))}</span></td>`;
      case "order": return `<td>${orderCodeHtml(r.orderCode, r.salesChannel === "ETSY_STORE")}</td>`;
      case "payee": return `<td><span class="cell-payee" translate="no">${esc(r.recipient || "—")}</span></td>`;
      case "qty": return `<td class="amount"><span class="cell-qty">${esc(r.productQty || "—")}</span></td>`;
      case "amount": return `<td class="amount"><span class="${sign}">${isIncome ? "+" : "−"}${m(r.amount)}</span></td>`;
      case "taxPercent": return `<td class="amount"><span class="cell-tax-pct">${pctLabel(r.taxPercent)}</span></td>`;
      case "afterTax": return `<td class="amount"><strong class="${sign}">${m(afterTaxOf(r))}</strong></td>`;
      case "region": return `<td>${regionText(r.saleRegion)}</td>`;
      case "origin": return `<td>${scopeText(r.originScope)}</td>`;
      case "invoice": return `<td>${r.invoiceId ? `<span class="cell-code">${esc(r.invoiceId)}</span>` : dash}</td>`;
      case "source": return `<td><span class="badge ${srcCls}">${sourceLabel(r.source)}</span></td>`;
      case "item": {
        const item = itemTotalOf(r);
        return `<td class="amount">${item ? m(item.value) : dash}</td>`;
      }
      case "discount": {
        const disc = discountOf(r);
        return `<td class="amount">${disc ? `<span class="minus">−${m(disc.value)}</span>` : dash}</td>`;
      }
      case "subtotal": {
        const sub = subtotalOf(r);
        return `<td class="amount">${sub != null ? m(sub) : dash}</td>`;
      }
      case "ship": return `<td class="amount">${Number(r.shippingAmount) ? m(r.shippingAmount) : dash}</td>`;
      case "tax": return `<td class="amount">${m(Number(r.taxAmount) || 0)}</td>`;
      case "fx": {
        const manual = hasMonthlyRate(date);
        const other = ccy === "EUR" ? "USD" : "EUR";
        return `<td class="amount">
          <span class="cell-fx${manual ? "" : " is-auto"}" title="${manual ? "Tỷ giá tự nhập" : "Chưa nhập tỷ giá tháng này · đang dùng mặc định 1"}">${fmtRate(eurToUsdOn(date))}${manual ? "" : " *"}</span>
          <div class="cell-sub">≈ ${money(afterTaxOf(r), other, date)}</div>
        </td>`;
      }
      case "costBefore":
      case "costTax":
      case "cost": {
        const cost = costOf(r, store.allExpenses);
        if (!cost.items.length) return `<td class="amount">${dash}</td>`;
        const d = cost.items[0].expenseDate || date;
        const before = toDisplay(cost.before, ccy, d);
        const after = toDisplay(cost.total, ccy, d);
        if (id === "costBefore") return `<td class="amount">${fmtCcy(before, ccy)}<div class="cell-sub">${costKindLabel(r)}</div></td>`;
        if (id === "costTax") return `<td class="amount">${fmtCcy(round2(after - before), ccy)}<div class="cell-sub">${pctLabel(cost.items[0].taxPercent)}</div></td>`;
        const ids = cost.items.map((x) => x.invoiceId).filter(Boolean);
        return `<td class="amount">
          <span class="minus">−${fmtCcy(after, ccy)}</span>
          <div class="cell-sub">${r.saleRegion === "IN_EU" ? "Ship" : "Xưởng"}${ids.length ? ` · <span translate="no">${esc(ids.join(", "))}</span>` : ""}</div>
        </td>`;
      }
      case "profit": {
        const profit = profitIn(r, store.allExpenses, ccy);
        return `<td class="amount"><strong class="${profit < 0 ? "minus" : "plus"}">${fmtCcy(profit, ccy)}</strong></td>`;
      }
      default: return "<td></td>";
    }
  }

  /** Bảng + phân trang (vẽ lại riêng khi gõ tìm kiếm để ô tìm kiếm không mất focus). */
  function tableHtml() {
    const rowsAll = filtered();
    const size = s.pageSize;
    const pages = Math.max(1, Math.ceil(rowsAll.length / size));
    const p = Math.min(s.page, pages);
    const rows = rowsAll.slice((p - 1) * size, p * size);
    const visibleOrder = s.colOrder.filter((id) => s.cols[id]);

    const body = rows.length
      ? rows.map((r) => `<tr class="clickable" data-action="view" data-id="${r.id}">${visibleOrder.map((id) => bodyCell(id, r)).join("")}</tr>`).join("")
      : `<tr>
          <td colspan="${visibleOrder.length}">
            <div class="empty-state">
              <div class="empty-state-icon">${icon(isIncome ? "trending-up" : "receipt")}</div>
              <strong>${isIncome ? "Chưa có khoản thu nào" : "Chưa có khoản chi nào"}</strong>
              <p>${s.q || s.cats.length || s.src || s.region || s.origin || s.status || s.check || s.from || s.to ? "Không có kết quả khớp với bộ lọc hiện tại." : isIncome ? "Bắt đầu bằng cách thêm khoản thu đầu tiên." : "Bắt đầu bằng cách thêm khoản chi đầu tiên."}</p>
            </div>
          </td>
        </tr>`;

    const pageNums = Array.from({ length: pages }, (_, i) => i + 1).filter((i) => i === 1 || i === pages || Math.abs(i - p) <= 2);
    const pager = rowsAll.length
      ? `<div class="pager">
          <div class="pager-info">
            <span class="muted">Hiển thị ${(p - 1) * size + 1} – ${Math.min(p * size, rowsAll.length)} trên tổng số ${rowsAll.length} bản ghi</span>
            <label class="pager-size muted">Số dòng / trang
              <input type="number" min="1" max="${MAX_PAGE_SIZE}" step="1" value="${size}" data-page-size title="Gõ số rồi Enter (1 – ${MAX_PAGE_SIZE})" />
            </label>
          </div>
          <div class="pager-pages">
            <button type="button" class="btn ghost pager-btn" data-action="page" data-page="${p - 1}"${p <= 1 ? " disabled" : ""}>Trước</button>
            ${pageNums.map((i) => `<button type="button" class="btn ${i === p ? "primary" : "ghost"} pager-btn" data-action="page" data-page="${i}">${i}</button>`).join("")}
            <button type="button" class="btn ghost pager-btn" data-action="page" data-page="${p + 1}"${p >= pages ? " disabled" : ""}>Sau</button>
          </div>
        </div>`
      : "";

    return `
      <div class="table-wrap">
        <table class="data-table">
          <thead><tr>${visibleOrder.map(headerCell).join("")}</tr></thead>
          <tbody>${body}</tbody>
        </table>
      </div>
      ${pager}`;
  }

  /**
   * Hàng bộ lọc: nhãn ở trên từng mục, lựa chọn ngắn dạng nút bấm (giống trang Báo cáo).
   * Khoản chi có thêm nguồn "Etsy" khi có phí quảng cáo nhập từ Etsy.
   */
  function filtersHtml() {
    const seg = (key, items) => `
      <div class="rpt-seg" role="group">
        ${items.map(([v, l]) => `<button type="button" class="rpt-seg-btn${String(s[key]) === String(v) ? " on" : ""}" data-action="set-filter" data-key="${key}" data-value="${esc(v)}">${esc(l)}</button>`).join("")}
      </div>`;
    const sources = [["", "Tất cả"], ["MANUAL", "Nhập tay"], isIncome ? ["ETSY", "Etsy"] : ["LINKED", "Từ khoản thu"]];
    if (!isIncome && list().some((r) => r.source === "ETSY")) sources.push(["ETSY", "Etsy"]);
    if (list().some((r) => r.source === "EXCEL_IMPORT")) sources.push(["EXCEL_IMPORT", "Excel"]);
    return `
      <div class="record-filters">
        <div class="rpt-ctl">
          <span>Thời gian</span>
          <div class="rpt-range${s.from || s.to ? " is-active" : ""}">
            ${dateFieldHtml(`${kind}-from`, s.from, 'data-filter="from"', "Từ ngày")}
            <span class="rpt-range-sep">→</span>
            ${dateFieldHtml(`${kind}-to`, s.to, 'data-filter="to"', "Đến ngày")}
          </div>
        </div>
        ${catPickHtml()}
        <div class="rpt-ctl"><span>Nguồn</span>${seg("src", sources)}</div>
        ${isIncome
          ? `<div class="rpt-ctl"><span>Khu vực</span>${seg("region", [["", "Tất cả"], ["IN_EU", "Trong EU"], ["OUTSIDE_EU", "Ngoài EU"]])}</div>
            ${ORDER_STATUSES.length ? `<div class="rpt-ctl">
              <span>Trạng thái</span>
              <select class="rpt-select${s.status ? " is-active" : ""}" data-filter="status" translate="no">${optionsHtml([["", "Tất cả"], ...ORDER_STATUSES.map((x) => [x.id, x.name])], s.status)}</select>
            </div>` : ""}`
          : `<div class="rpt-ctl">
              <span>Phạm vi</span>
              <select class="rpt-select${s.origin ? " is-active" : ""}" data-filter="origin">${optionsHtml([["", "Tất cả"], ...SCOPES.map((x) => [x.id, x.name])], s.origin)}</select>
            </div>
            <div class="rpt-ctl">
              <span>Kiểm tra</span>
              <select class="rpt-select${s.check ? " is-active" : ""}" data-filter="check">${optionsHtml(CHECK_FILTERS, s.check)}</select>
            </div>`}
      </div>`;
  }

  /**
   * Bộ lọc nhóm nâng cao: tick nhiều nhóm sản phẩm / loại chi cùng lúc, hoặc tick cả một nhóm loại đã lưu (dùng chung
   * với trang Báo cáo; chỉ lấy các loại thuộc trang này, nhóm không có loại nào của trang này thì hiện mờ). Các loại
   * đang tick lưu được thành nhóm mới ngay tại đây. Bảng lọc lại ngay khi tick; bấm Xong hoặc ra ngoài thì đóng khung.
   * Nút hiện tên nhóm khi các loại đang chọn đúng bằng một nhóm.
   */
  function catPickHtml() {
    const sel = new Set(s.cats);
    const own = new Set(cats().map((c) => String(c.id)));
    const groups = CATEGORY_GROUPS.map((g) => ({ id: g.id, name: g.name, ids: g.categoryIds.map(String).filter((id) => own.has(id)) }));
    const items = [...(isIncome ? [["none", NO_GROUP]] : []), ...cats().map((c) => [String(c.id), c.name])];
    const title = isIncome ? "Nhóm sản phẩm" : "Loại chi";
    const allOn = items.length > 0 && items.every(([id]) => sel.has(id));
    const exact = groups.find((g) => g.ids.length && g.ids.length === sel.size && g.ids.every((id) => sel.has(id)));
    const label = exact ? `Nhóm: ${exact.name}` : sel.size ? `Đã chọn ${sel.size} ${isIncome ? "nhóm" : "loại"}` : "Tất cả";
    const canSave = s.cats.some((id) => id !== "none");
    return `
      <div class="rpt-ctl rpt-pick-wrap">
        <span>${title}</span>
        <button type="button" class="rpt-pick-btn${sel.size ? " on" : ""}" data-action="pick-toggle" aria-expanded="${s.pickOpen}">
          <span translate="no">${esc(label)}</span>${icon(s.pickOpen ? "chevron-up" : "chevron-down", 14)}
        </button>
        ${s.pickOpen ? `
          <div class="rpt-pick-panel">
            <div class="rpt-pick-cols">
              <div class="rpt-pick-col">
                <div class="rpt-pick-head"><b>Nhóm loại đã lưu</b></div>
                ${groups.map((g) => g.ids.length
                  ? `<label class="rpt-pick-item"><input type="checkbox" data-pick-group="${g.id}"${g.ids.every((id) => sel.has(id)) ? " checked" : ""} /> <span translate="no">${esc(g.name)} (${g.ids.length})</span></label>`
                  : `<label class="rpt-pick-item is-off" title="Nhóm này không có ${title.toLowerCase()} nào"><input type="checkbox" disabled /> <span translate="no">${esc(g.name)} (0)</span></label>`).join("")
                  || '<span class="muted rpt-pick-empty">Chưa có nhóm nào. Tick các loại bên cạnh rồi lưu thành nhóm.</span>'}
              </div>
              <div class="rpt-pick-col">
                <div class="rpt-pick-head"><b>${title}</b>
                  <button type="button" class="link-btn" data-action="pick-all">${allOn ? "Bỏ hết" : "Chọn hết"}</button>
                </div>
                ${items.map(([id, name]) => `
                  <label class="rpt-pick-item"><input type="checkbox" data-pick="${esc(id)}"${sel.has(id) ? " checked" : ""} /> <span${id === "none" ? "" : ' translate="no"'}>${esc(name)}</span></label>`).join("")}
              </div>
            </div>
            <div class="rpt-pick-foot">
              <input type="text" class="toolbar-ctrl" id="rec-new-group" placeholder="Tên nhóm mới, VD: Hoa handmade" maxlength="150" aria-label="Tên nhóm mới" />
              <button type="button" class="btn secondary sm" data-action="pick-save"${canSave ? "" : " disabled"}>${icon("plus", 13)} Lưu thành nhóm</button>
              <span class="rpt-pick-spacer"></span>
              <button type="button" class="btn ghost sm" data-action="pick-clear">Bỏ chọn</button>
              <button type="button" class="btn primary sm" data-action="pick-close">Xong</button>
            </div>
          </div>` : ""}
      </div>`;
  }

  /**
   * Lưu các loại đang tick thành nhóm loại mới (dùng chung với trang Báo cáo) với tên vừa gõ; "Chưa phân nhóm" không
   * đưa vào nhóm được nên bỏ qua.
   */
  async function saveCatGroup() {
    const input = root.querySelector("#rec-new-group");
    const name = input?.value.trim();
    if (!name) { toast("Nhập tên nhóm trước khi lưu."); input?.focus(); return; }
    const ids = s.cats.filter((id) => id !== "none").map(Number);
    const res = await addGroup(name, ids);
    if (res?.id) {
      toast(`Đã lưu nhóm "${name}"`);
      render(root);
    }
  }

  /**
   * Đổi các loại đang lọc rồi vẽ lại, giữ nguyên chỗ đang cuộn và tên nhóm đang gõ trong khung chọn loại. `ids`: các
   * id cần bật / tắt.
   */
  function setPicked(ids, on) {
    const cur = new Set(s.cats);
    ids.forEach((id) => (on ? cur.add(id) : cur.delete(id)));
    s.cats = [...cur];
    s.page = 1;
    const top = root.querySelector(".rpt-pick-cols")?.scrollTop || 0;
    const draft = root.querySelector("#rec-new-group")?.value || "";
    render(root);
    const cols = root.querySelector(".rpt-pick-cols");
    if (cols) cols.scrollTop = top;
    const input = root.querySelector("#rec-new-group");
    if (input) input.value = draft;
  }

  /**
   * Nhận bộ lọc từ địa chỉ `params` (trang Báo cáo mở tab mới tới đây): from, to (yyyy-mm-dd), cats (id cách nhau dấu
   * phẩy, "none" = chưa phân nhóm), src, region, origin, status (id trạng thái đơn), check (trạng thái kiểm tra khoản chi), q. Có ít nhất một tham số thì thay toàn bộ bộ lọc đang có và
   * mở hàng bộ lọc để thấy ngay đang lọc gì. `cats` chỉ giữ các loại của trang này (trang Thu & chi truyền chung một
   * danh sách cho cả hai phía); không còn loại nào thì giữ nguyên để danh sách trống đúng như báo cáo.
   * Trả về true nếu đã áp dụng.
   */
  function applyQueryFilters(params = query) {
    if (!["from", "to", "cats", "src", "region", "origin", "status", "check", "q"].some((k) => params.has(k))) return false;
    const iso = (v) => (/^\d{4}-\d{2}-\d{2}$/.test(v || "") ? v : "");
    const own = new Set(["none", ...cats().map((c) => String(c.id))]);
    const picked = (params.get("cats") || "").split(",").map((x) => x.trim()).filter(Boolean);
    const mine = picked.filter((id) => own.has(id));
    Object.assign(s, {
      q: params.get("q") || "",
      cats: mine.length ? mine : picked,
      src: params.get("src") || "", region: params.get("region") || "", origin: params.get("origin") || "", status: params.get("status") || "", check: params.get("check") || "",
      from: iso(params.get("from")), to: iso(params.get("to")), page: 1, showFilters: true, viewId: null,
    });
    return true;
  }

  /** Modal chọn cột hiển thị và thứ tự cột của bảng. */
  function colsModalHtml() {
    if (!s.colsOpen) return `<div class="modal-back" data-close="cols"></div>`;
    return `
      <div class="modal-back open" data-close="cols">
        <div class="modal cols-modal">
          <h3>${isIncome ? "Cột danh sách khoản thu" : "Cột danh sách khoản chi"}</h3>
          <p>Chọn cột cần hiển thị và dùng mũi tên để thay đổi thứ tự từ trái sang phải.</p>
          <div class="col-picker-actions">
            <button class="btn ghost" type="button" data-action="cols-all">Chọn tất cả</button>
            <button class="btn ghost" type="button" data-action="cols-none">Bỏ chọn</button>
          </div>
          <div class="col-picker">
            ${s.draftOrder.map((id, index) => {
              const c = defsById[id];
              return `
                <div class="col-pick${c.lock ? " is-lock" : ""}">
                  <label>
                    <input type="checkbox" data-col="${c.id}"${s.draftCols[c.id] ? " checked" : ""}${c.lock ? " disabled" : ""} />
                    <span>${esc(c.label)}${c.lock ? " · luôn hiện" : ""}</span>
                  </label>
                  <span class="col-order-actions">
                    <button type="button" aria-label="Đưa cột sang trái" data-action="col-move" data-id="${c.id}" data-step="-1"${index === 0 ? " disabled" : ""}>←</button>
                    <button type="button" aria-label="Đưa cột sang phải" data-action="col-move" data-id="${c.id}" data-step="1"${index === s.draftOrder.length - 1 ? " disabled" : ""}>→</button>
                  </span>
                </div>`;
            }).join("")}
          </div>
          <div class="modal-actions">
            <button class="btn ghost" type="button" data-action="cols-default">Mặc định</button>
            <button class="btn secondary" type="button" data-action="cols-cancel">Hủy</button>
            <button class="btn primary" type="button" data-action="cols-apply">Áp dụng</button>
          </div>
        </div>
      </div>`;
  }

  // ---------------------------------------------------------------- Đồng bộ Etsy

  /**
   * HTML trạng thái kết nối Etsy của shop đang chọn: chưa có shop, chưa có / sai key (mở hộp Quản lý shop để nhập),
   * chưa đăng nhập Etsy, hoặc đã kết nối.
   */
  function etsyStatusHtml(st) {
    const shopId = s.etsy.shopId;
    if (!shopId) {
      return `
        <div class="etsy-status">
          ${icon("store", 16)}
          <div><b>Chưa có shop nào.</b> Thêm shop và nhập key app Etsy của shop để đồng bộ đơn.</div>
          <button class="btn primary sm" type="button" data-open-shops>${icon("plus", 14)} Thêm shop</button>
        </div>`;
    }
    if (!st) return '<div class="etsy-status">Đang kiểm tra kết nối…</div>';
    if (!st.configured || st.keyError) {
      return `
        <div class="etsy-status warn">
          ${icon("key-round", 16)}
          <div><b>${st.configured ? "Etsy chưa nhận key của shop này." : "Shop này chưa có key Etsy."}</b>
            ${st.keyError ? `<span class="muted">${esc(st.keyError)}</span>` : "Nhập Keystring và Shared Secret của app Etsy trong Quản lý shop."}</div>
          <button class="btn primary sm" type="button" data-open-shops="${shopId}">${icon("key-round", 14)} Nhập key</button>
        </div>`;
    }
    if (!st.connected) {
      return `
        <div class="etsy-status">
          ${icon("link", 16)}
          <div><b>Đã có key, chưa đăng nhập Etsy.</b> Bấm nút bên phải và đăng nhập đúng tài khoản chủ shop để cấp quyền đọc đơn hàng${st.shopId ? ` của shop <code translate="no">${esc(st.shopId)}</code>` : ""}.</div>
          <a class="btn primary sm" href="${esc(etsyConnectUrl(shopId))}">${icon("link", 14)} Kết nối Etsy</a>
        </div>`;
    }
    return `
      <div class="etsy-status ok">
        ${icon("check", 16)}
        <div><b>Đã kết nối shop Etsy${st.shopId ? ` <span translate="no">${esc(st.shopId)}</span>` : ""}.</b> Đơn đã nhập sẽ không bị nhập trùng.</div>
        <button class="btn ghost sm" type="button" data-action="etsy-disconnect">Ngắt kết nối</button>
      </div>`;
  }

  /** Ô chọn shop trong hộp Đồng bộ Etsy (đổi shop thì tải lại trạng thái, bỏ danh sách đơn cũ) và nút Quản lý shop. */
  function etsyShopPickHtml() {
    if (!SHOPS.length) return "";
    return `
      <div class="etsy-shop-pick">
        <label>Shop
          <select data-etsy-shop>${optionsHtml(SHOPS.map((x) => [x.id, x.connected ? x.name : `${x.name} (chưa kết nối)`]), s.etsy.shopId)}</select>
        </label>
        ${shopBadgeHtml(s.etsy.shopId, "", true)}
        <button class="btn ghost sm" type="button" data-open-shops>${icon("settings", 14)} Quản lý shop</button>
      </div>`;
  }

  /** Modal Etsy: trạng thái kết nối, đồng bộ tự động, tỷ giá theo tháng, danh sách đơn để chọn nhập. */
  function etsyModalHtml() {
    const e = s.etsy;
    if (!e.open) return `<div class="modal-back" data-close="etsy"></div>`;
    const orders = e.orders || [];
    const picked = orders.filter((o) => e.selected.has(o.receiptId));
    const pickedTotal = picked.reduce((t, o) => t + toDisplay(usdOf(o.amountAfterTax, o.currency, o.date), store.ccy, o.date), 0);
    const orderMoney = (v, c) => (c === "USD" || c === "EUR" ? fmtCcy(v, c) : `${round2(Number(v) || 0)} ${c}`);
    const selectable = orders.filter((o) => !o.imported);
    const allPicked = selectable.length > 0 && selectable.every((o) => e.selected.has(o.receiptId));
    let body;
    if (e.loading) body = '<div class="etsy-empty">Đang tải đơn hàng từ Etsy…</div>';
    else if (e.error) body = `<div class="etsy-empty error">${esc(e.error)}</div>`;
    else if (!e.orders) body = '<div class="etsy-empty"><span>Chọn khoảng ngày rồi bấm <b>Tải đơn hàng</b>.</span></div>';
    else if (!orders.length) body = '<div class="etsy-empty">Không có đơn nào trong khoảng ngày này.</div>';
    else {
      body = `
        <div class="table-wrap etsy-table-wrap">
          <table class="etsy-table">
            <thead><tr>
              <th><input type="checkbox" data-etsy-all${allPicked ? " checked" : ""}${selectable.length ? "" : " disabled"} aria-label="Chọn tất cả" /></th>
              <th>Ngày</th><th>Mã đơn</th><th>Sản phẩm</th><th class="amount">SL</th><th>Nơi nhận</th>
              <th class="amount">Trước thuế</th><th class="amount">Thuế</th><th class="amount">Sau thuế</th>
            </tr></thead>
            <tbody>
              ${orders.map((o) => `
                <tr class="${o.imported ? "is-imported" : ""}">
                  <td><input type="checkbox" data-etsy-pick="${esc(o.receiptId)}"${e.selected.has(o.receiptId) ? " checked" : ""}${o.imported ? " disabled" : ""} /></td>
                  <td>${esc(dmy(o.date))}</td>
                  <td>${orderCodeHtml(o.receiptId, true)}</td>
                  <td><span translate="no">${esc(o.description)}</span>${o.imported ? ' <span class="badge ok">Đã nhập</span>' : ""}${o.note ? `<div class="muted etsy-note" translate="no">${esc(o.note)}</div>` : ""}</td>
                  <td class="amount">${o.quantity}</td>
                  <td><span translate="no">${esc(o.country)}</span> · <span class="muted">${o.saleRegion === "IN_EU" ? "EU" : "Ngoài EU"}</span></td>
                  <td class="amount">${esc(orderMoney(o.amount, o.currency))}</td>
                  <td class="amount muted">${esc(orderMoney(Number(o.amountAfterTax) - Number(o.amount), o.currency))}<div class="etsy-note">${esc(pctLabel(o.taxPercent))}</div></td>
                  <td class="amount"><b>${esc(orderMoney(o.amountAfterTax, o.currency))}</b></td>
                </tr>`).join("")}
            </tbody>
          </table>
        </div>`;
    }
    return `
      <div class="modal-back open" data-close="etsy">
        <div class="modal etsy-modal">
          <div class="etsy-head">
            <h3>${icon("store", 18)} Đồng bộ đơn hàng Etsy</h3>
            <button class="icon-ghost" type="button" aria-label="Đóng" data-action="etsy-close">${icon("x")}</button>
          </div>
          ${etsyShopPickHtml()}
          ${etsyStatusHtml(e.status)}
          ${etsyAutoHtml(store.etsyAuto)}
          <form class="etsy-range" data-form="etsy-load">
            <label>Từ ngày ${dateFieldHtml("etsy-from", e.from, 'name="from" required', "Từ ngày")}</label>
            <label>Đến ngày ${dateFieldHtml("etsy-to", e.to, 'name="to" required', "Đến ngày")}</label>
            <button class="btn secondary sm" type="submit"${e.loading || !e.status?.ready ? " disabled" : ""}>${icon("refresh-cw", 14)} Tải đơn hàng</button>
            <span class="etsy-quick">
              ${ETSY_RANGES.map(([id, label]) => `<button class="btn ghost sm" type="button" data-action="etsy-range" data-range="${id}">${label}</button>`).join("")}
            </span>
            ${orders.length ? `<span class="muted etsy-count">${orders.length} đơn · ${orders.filter((o) => o.imported).length} đã nhập</span>` : ""}
          </form>
          ${etsyRatesHtml()}
          ${body}
          <div class="modal-actions etsy-foot">
            <span class="muted">${picked.length ? `Đã chọn ${picked.length} đơn · ${esc(fmtCcy(pickedTotal, store.ccy))} (gồm thuế)` : "Đơn nhập vào để trống nhóm sản phẩm (nhập sau), kênh bán Etsy Store."}
              ${SHOPS.length > 1 && shopById(e.shopId) ? `Shop: ${shopBadgeHtml(e.shopId)}` : ""}
              ${defaultStatus() ? `Trạng thái: ${statusBadgeHtml({ t: defaultStatus().name, color: defaultStatus().color })}` : ""}</span>
            <button class="btn secondary" type="button" data-action="etsy-close">Đóng</button>
            <button class="btn primary" type="button" data-action="etsy-import"${picked.length && !e.importing ? "" : " disabled"}>
              ${e.importing ? "Đang nhập…" : `Nhập ${picked.length || ""} đơn`}
            </button>
          </div>
        </div>
      </div>`;
  }

  /** Mục "Tự động đồng bộ" trong hộp Đồng bộ Etsy: bật / tắt, chu kỳ, kết quả lần chạy gần nhất, nút chạy ngay. */
  function etsyAutoHtml(a) {
    if (!a) return "";
    const intervals = [[15, "15 phút"], [30, "30 phút"], [60, "1 giờ"], [360, "6 giờ"], [1440, "1 ngày"]];
    const when = (v) => new Date(v).toLocaleString("vi-VN", { hour: "2-digit", minute: "2-digit", day: "2-digit", month: "2-digit" });
    const last = a.lastRunAt
      ? `Lần cuối ${when(a.lastRunAt)}: ${a.lastError ? `<span class="minus">${esc(a.lastError)}</span>` : `nhập ${a.lastImported} đơn mới`}`
      : "Chưa chạy lần nào";
    return `
      <div class="etsy-auto${a.enabled ? " on" : ""}">
        <label class="etsy-auto-toggle">
          <input type="checkbox" data-etsy-auto${a.enabled ? " checked" : ""}${a.ready ? "" : " disabled"} />
          <span class="etsy-switch" aria-hidden="true"></span>
          <b>Tự động đồng bộ</b>
        </label>
        <label class="etsy-auto-every">mỗi
          <select data-etsy-interval>${optionsHtml(intervals, a.intervalMinutes)}</select>
        </label>
        <span class="etsy-auto-info muted">${a.ready ? `Lấy đơn ${a.lookbackDays} ngày gần nhất, đơn đã nhập thì bỏ qua · ${last}` : "Kết nối Etsy để bật tự động đồng bộ."}</span>
        <button class="btn ghost sm" type="button" data-action="etsy-auto-run"${a.ready && !a.running && !s.etsy.autoRunning ? "" : " disabled"}>
          ${icon("refresh-cw", 14)} ${a.running || s.etsy.autoRunning ? "Đang đồng bộ…" : "Đồng bộ ngay"}
        </button>
      </div>`;
  }

  /** Bật / tắt đồng bộ Etsy tự động với chu kỳ `interval` phút. */
  async function saveEtsyAuto(enabled, interval) {
    try {
      store.etsyAuto = await setEtsyAutoSync(enabled, interval);
      toast(enabled ? `Đã bật tự động đồng bộ Etsy (mỗi ${interval >= 60 ? `${interval / 60} giờ` : `${interval} phút`})` : "Đã tắt tự động đồng bộ Etsy");
    } catch (err) {
      toast(err.message);
    }
    render(root);
  }

  /** Chạy đồng bộ Etsy tự động ngay, báo số đơn mới, rồi cập nhật nhãn "Đã nhập" của danh sách đơn đang xem. */
  async function runEtsyAuto() {
    s.etsy.autoRunning = true;
    render(root);
    try {
      const a = await runEtsyAutoSync();
      store.etsyAuto = a;
      store.etsyAutoSeen = a.lastRunAt;
      if (a.lastError) toast(a.lastError);
      else toast(a.lastImported ? `Đã nhập ${a.lastImported} đơn Etsy mới` : "Không có đơn Etsy mới");
      if (a.lastImported) await reload();
    } catch (err) {
      toast(err.message);
    }
    s.etsy.autoRunning = false;
    if (s.etsy.orders) loadEtsyOrders();
    else render(root);
  }

  const ETSY_RANGES = [["month", "Tháng này"], ["prev-month", "Tháng trước"], ["quarter", "Quý này"], ["prev-quarter", "Quý trước"]];

  /** Khoảng ngày [from, to] của nút chọn nhanh. Kỳ đã qua lấy trọn kỳ, kỳ hiện tại lấy đến hôm nay. */
  function etsyRange(id) {
    const now = new Date();
    const months = id.endsWith("quarter") ? 3 : 1;
    const start = Math.floor(now.getMonth() / months) * months - (id.startsWith("prev") ? months : 0);
    const from = new Date(now.getFullYear(), start, 1);
    const end = new Date(now.getFullYear(), start + months, 0);
    return [localISO(from), localISO(end < now ? end : now)];
  }

  /** Các tháng (yyyy-MM) nằm trong khoảng ngày đang chọn, tối đa 13 tháng. */
  function monthsBetween(from, to) {
    if (!from || !to) return [];
    const [a, b] = from <= to ? [from, to] : [to, from];
    const out = [];
    let [y, m] = a.split("-").map(Number);
    while (out.length < 13) {
      const key = `${y}-${String(m).padStart(2, "0")}`;
      if (key > b.slice(0, 7)) break;
      out.push(key);
      if (++m > 12) { m = 1; y++; }
    }
    return out;
  }

  /** Ô nhập tỷ giá EUR → USD cho từng tháng trong khoảng ngày; để trống = mặc định 1. */
  function etsyRatesHtml() {
    const months = monthsBetween(s.etsy.from, s.etsy.to);
    if (!months.length) return "";
    const rates = s.etsy.rates || {};
    return `
      <div class="etsy-rates">
        <span class="etsy-rates-title">${icon("refresh-cw", 13)} Tỷ giá 1 EUR = ? USD theo tháng
          <span class="muted">(tự nhập; để trống = mặc định 1)</span></span>
        <div class="etsy-rates-list">
          ${months.map((m) => `
            <label>${esc(m.slice(5))}/${esc(m.slice(0, 4))}
              <input type="number" step="0.0001" min="0" data-fx-month="${m}" value="${rates[m] ?? ""}" placeholder="1" />
            </label>`).join("")}
        </div>
      </div>`;
  }

  /**
   * Lưu tỷ giá tự nhập của tháng `month` (để trống / không hợp lệ = xóa, dùng mặc định 1 EUR = 1 USD),
   * rồi tính lại các đơn Etsy đang hiện theo tỷ giá mới.
   */
  async function saveEtsyRate(month, value) {
    const rate = Number(value);
    try {
      if (value === "" || !(rate > 0)) {
        if (s.etsy.rates?.[month] != null) await deleteFxMonthly(month);
        delete s.etsy.rates[month];
        toast(`Tháng ${month.slice(5)}/${month.slice(0, 4)}: dùng mặc định 1 EUR = 1 USD`);
      } else {
        const saved = await setFxMonthly(month, rate);
        s.etsy.rates[month] = saved.eurToUsd;
        toast(`Đã lưu tỷ giá tháng ${month.slice(5)}/${month.slice(0, 4)}: 1 EUR = ${saved.eurToUsd} USD`);
      }
    } catch (err) {
      toast(err.message);
      return;
    }
    loadFx();
    if (s.etsy.orders) loadEtsyOrders();
    else render(root);
  }

  /**
   * Shop mặc định khi mở hộp Đồng bộ Etsy: shop đang chọn trước đó (nếu còn) → shop đang xem trên thanh trên cùng →
   * shop đầu tiên đã kết nối → shop đầu tiên; chưa có shop nào thì null.
   */
  function defaultEtsyShopId() {
    if (shopById(s.etsy.shopId)) return s.etsy.shopId;
    return viewedShop()?.id ?? SHOPS.find((x) => x.connected)?.id ?? SHOPS[0]?.id ?? null;
  }

  /**
   * Mở modal Etsy (mặc định 30 ngày gần nhất) cho shop `shopId` (bỏ trống = shop mặc định) và tải trạng thái kết nối của
   * shop, tỷ giá, đồng bộ tự động. Đổi sang shop khác thì bỏ danh sách đơn của shop cũ.
   */
  async function openEtsy(shopId) {
    const today = new Date();
    const from = new Date(today);
    from.setDate(from.getDate() - 30);
    const nextShop = shopId ?? defaultEtsyShopId();
    const sameShop = nextShop === s.etsy.shopId;
    s.etsy = {
      ...s.etsy, open: true, status: null, error: "", shopId: nextShop, from: s.etsy.from || localISO(from), to: s.etsy.to || localISO(today),
      ...(sameShop ? {} : { orders: null, selected: new Set() }),
    };
    render(root);
    try {
      const [status, rates, auto] = await Promise.all([
        nextShop ? etsyStatus(nextShop) : null, fxMonthly().catch(() => []), etsyAutoSync().catch(() => null),
      ]);
      if (auto) store.etsyAuto = auto;
      if (s.etsy.shopId !== nextShop) return;
      s.etsy.status = status;
      if (status?.keyError) console.warn(`Key Etsy của shop chưa dùng được: ${status.keyError}`);
      s.etsy.rates = Object.fromEntries((rates || []).map((r) => [r.month, r.eurToUsd]));
    } catch (err) {
      s.etsy.status = { ready: false, configured: false, redirectUri: "" };
      s.etsy.error = err.message;
    }
    if (s.etsy.open) render(root);
  }

  /** Tải đơn Etsy trong khoảng ngày đang chọn; tự chọn sẵn các đơn chưa nhập. */
  async function loadEtsyOrders() {
    s.etsy = { ...s.etsy, loading: true, error: "", orders: null, selected: new Set() };
    render(root);
    try {
      const orders = await etsyOrders(s.etsy.shopId, s.etsy.from, s.etsy.to);
      s.etsy.orders = orders;
      s.etsy.selected = new Set(orders.filter((o) => !o.imported).map((o) => o.receiptId));
    } catch (err) {
      s.etsy.error = err.message;
    }
    s.etsy.loading = false;
    if (s.etsy.open) render(root);
  }

  /** Nhập các đơn Etsy đã chọn thành khoản thu (bỏ qua đơn trùng) rồi tải lại dữ liệu. */
  async function importEtsy() {
    const picked = (s.etsy.orders || []).filter((o) => s.etsy.selected.has(o.receiptId));
    if (!picked.length) return;
    s.etsy.importing = true;
    render(root);
    try {
      const res = await etsyImport(s.etsy.shopId, picked);
      toast(`Đã nhập ${res.imported} đơn Etsy${res.skipped ? `, bỏ qua ${res.skipped} đơn trùng` : ""}`);
      s.etsy.importing = false;
      await reload();
      await loadEtsyOrders();
    } catch (err) {
      toast(err.message);
      s.etsy.importing = false;
      render(root);
    }
  }

  /** Modal quản lý dùng chung: danh sách, API và tên gọi của loại thu / loại chi, hoặc phạm vi khoản chi (catsMode = "scope"). */
  const catsList = () => (s.catsMode === "scope" ? SCOPES : cats());
  const catsApiKind = () => (s.catsMode === "scope" ? "scope" : kind);
  const catsLabel = () => (s.catsMode === "scope" ? "phạm vi" : isIncome ? "nhóm sản phẩm" : "loại chi");

  /**
   * Modal thêm / đổi tên / xóa loại thu, loại chi hoặc phạm vi khoản chi.
   * Phạm vi xóa được cả khi đang dùng (backend để trống phạm vi của các khoản đó); loại thu / chi thì không.
   */
  function catsModalHtml() {
    if (!s.catsOpen) return `<div class="modal-back" data-close="cats"></div>`;
    const label = catsLabel();
    const freeDelete = s.catsMode === "scope";
    const rows = catsList().map((c) => {
      const used = Number(c.used) || 0;
      if (s.catEditId === c.id) {
        return `
          <li class="cat-row is-editing">
            <form class="cat-inline-form" data-form="cat-edit" data-id="${c.id}">
              <input name="name" value="${esc(c.name)}" maxlength="150" required aria-label="Tên ${label}" />
              <button class="btn primary sm" type="submit">${icon("check", 14)} Lưu</button>
              <button class="btn ghost sm" type="button" data-action="cat-edit-cancel">Hủy</button>
            </form>
          </li>`;
      }
      return `
        <li class="cat-row">
          <span class="badge record-list-label ${catTone(c.id)}">${esc(c.name)}</span>
          <span class="cat-used muted">${used ? `${used} khoản` : "Chưa dùng"}</span>
          <span class="cat-row-actions">
            <button type="button" class="icon-ghost" title="Đổi tên" data-action="cat-edit" data-id="${c.id}">${icon("pencil", 15)}</button>
            <button type="button" class="icon-ghost danger" data-action="cat-delete" data-id="${c.id}"
              title="${used && !freeDelete ? `Đang dùng bởi ${used} khoản, không thể xóa` : "Xóa"}"${used && !freeDelete ? " disabled" : ""}>${icon("trash-2", 15)}</button>
          </span>
        </li>`;
    }).join("");
    return `
      <div class="modal-back open" data-close="cats">
        <div class="modal cats-modal">
          <h3>${icon(s.catsMode === "scope" ? "map-pin" : "tags", 17)} Quản lý ${label}</h3>
          <p>${freeDelete
            ? "Thêm, đổi tên hoặc xóa phạm vi tự do. Xóa phạm vi đang dùng thì các khoản đó chuyển về để trống phạm vi."
            : `Thêm, đổi tên hoặc xóa ${label}. Chỉ xóa được ${label} chưa có khoản nào sử dụng.`}</p>
          <form class="cat-inline-form cat-add-form" data-form="cat-add">
            <input name="name" placeholder="Tên ${label} mới, ví dụ: ${s.catsMode === "scope" ? "Trong EU" : isIncome ? "Trang sức" : "Phí Etsy"}" maxlength="150" required aria-label="Tên ${label} mới" />
            <button class="btn primary sm" type="submit">${icon("plus", 14)} Thêm</button>
          </form>
          <ul class="cat-list">${rows || `<li class="cat-row muted">Chưa có ${label} nào.</li>`}</ul>
          <div class="modal-actions">
            <button class="btn secondary" type="button" data-action="cats-close">Đóng</button>
          </div>
        </div>
      </div>`;
  }

  /** Màu gợi ý cho trạng thái mới, lần lượt theo số trạng thái đã có. */
  const STATUS_COLORS = ["#2563EB", "#16A34A", "#D97706", "#DC2626", "#7C3AED", "#0891B2", "#DB2777", "#64748B"];

  /**
   * Modal quản lý trạng thái đơn: thêm (tên + màu), đổi tên, đổi màu (chọn màu là lưu ngay), chọn trạng thái mặc định
   * cho đơn mới (thêm tay và đơn Etsy nhập về), xóa. Trạng thái mặc định không xóa được; xóa trạng thái khác thì các
   * đơn của nó chuyển sang trạng thái mặc định.
   */
  function statusModalHtml() {
    if (!s.statusOpen) return `<div class="modal-back" data-close="status"></div>`;
    const rows = ORDER_STATUSES.map((x) => {
      const used = Number(x.used) || 0;
      const color = statusColor(x.color);
      if (s.statusEditId === x.id) {
        return `
          <li class="cat-row is-editing">
            <form class="cat-inline-form" data-form="status-edit" data-id="${x.id}">
              <input name="name" value="${esc(x.name)}" maxlength="150" required aria-label="Tên trạng thái" translate="no" />
              <button class="btn primary sm" type="submit">${icon("check", 14)} Lưu</button>
              <button class="btn ghost sm" type="button" data-action="status-edit-cancel">Hủy</button>
            </form>
          </li>`;
      }
      return `
        <li class="cat-row status-row">
          <input type="color" class="status-color" value="${color}" data-status-color="${x.id}" title="Đổi màu" aria-label="Màu của trạng thái" />
          ${statusBadgeHtml({ t: x.name, color })}
          ${x.isDefault
            ? '<span class="status-default on">Mặc định</span>'
            : `<button type="button" class="status-default" data-action="status-default" data-id="${x.id}" title="Đơn mới (thêm tay, nhập từ Etsy) nhận trạng thái này">Đặt mặc định</button>`}
          <span class="cat-used muted">${used ? `${used} đơn` : "Chưa dùng"}</span>
          <span class="cat-row-actions">
            <button type="button" class="icon-ghost" title="Đổi tên" data-action="status-edit" data-id="${x.id}">${icon("pencil", 15)}</button>
            <button type="button" class="icon-ghost danger" data-action="status-delete" data-id="${x.id}"
              title="${x.isDefault ? "Trạng thái mặc định không xóa được" : "Xóa"}"${x.isDefault ? " disabled" : ""}>${icon("trash-2", 15)}</button>
          </span>
        </li>`;
    }).join("");
    const nextColor = STATUS_COLORS[ORDER_STATUSES.length % STATUS_COLORS.length];
    return `
      <div class="modal-back open" data-close="status">
        <div class="modal cats-modal">
          <h3>${icon("circle-check", 17)} Trạng thái đơn</h3>
          <p>Tự tạo trạng thái và màu hiển thị (không lấy trạng thái từ Etsy). Đơn mới thêm tay và đơn Etsy nhập về nhận trạng thái <b>Mặc định</b>. Bấm ô màu để đổi màu.</p>
          <form class="cat-inline-form cat-add-form" data-form="status-add">
            <input type="color" name="color" class="status-color" value="${nextColor}" aria-label="Màu của trạng thái mới" title="Chọn màu" />
            <input name="name" placeholder="Tên trạng thái mới, ví dụ: Đang làm" maxlength="150" required aria-label="Tên trạng thái mới" />
            <button class="btn primary sm" type="submit">${icon("plus", 14)} Thêm</button>
          </form>
          <ul class="cat-list">${rows || '<li class="cat-row muted">Chưa có trạng thái nào.</li>'}</ul>
          <div class="modal-actions">
            <button class="btn secondary" type="button" data-action="status-close">Đóng</button>
          </div>
        </div>
      </div>`;
  }

  let root = null;
  let query = new URLSearchParams();

  /**
   * Form đang mở theo địa chỉ (?new=1 hoặc ?edit=id): trả về { rec } (rec = null khi thêm mới), không mở thì null.
   * Đơn Etsy không có form sửa (phí quảng cáo Etsy thì có).
   */
  function formTarget() {
    const formNew = query.get("new") === "1";
    const formEdit = query.get("edit");
    if (!formNew && !formEdit) return null;
    const rec = formEdit ? list().find((x) => x.id === Number(formEdit)) || null : null;
    if (isEtsyLocked(rec)) return null;
    return { rec };
  }

  /**
   * Đóng form thêm / sửa. `backToId`: id khoản cần mở lại panel chi tiết (Hủy / Cập nhật quay về chi tiết của khoản đó);
   * không truyền = đóng hẳn (bấm ra ngoài).
   */
  function closeForm(backToId = null) {
    navigate(basePath, true);
    if (backToId) openView(backToId, false);
  }

  /**
   * Vẽ toàn bộ trang vào `el` theo tham số địa chỉ `q`. Xử lý trước các tham số đặc biệt:
   * ?etsy=connected / error (quay về từ trang đăng nhập Etsy), ?view=id (mở thẳng chi tiết một khoản).
   * Mở form khác (thêm mới / sửa khoản khác) thì bỏ danh sách file đang chọn.
   */
  function render(el, q) {
    root = el;
    if (q) query = q;
    if (applyQueryFilters()) {
      navigate(basePath, true);
      return;
    }
    const hasFilters = Boolean(s.cats.length || s.src || s.region || s.origin || s.status || s.check || s.from || s.to);
    const form = formTarget();
    const viewRec = s.viewId ? list().find((x) => x.id === s.viewId) : null;
    const etsyResult = query.get("etsy");
    if (etsyResult) {
      const connectedShop = Number(query.get("shop")) || undefined;
      toast(etsyResult === "connected" ? `Đã kết nối Etsy cho shop ${shopById(connectedShop)?.name || ""}`.trim() : "Kết nối Etsy không thành công");
      navigate(basePath, true);
      reload().then(() => openEtsy(connectedShop));
      return;
    }
    const viewParam = Number(query.get("view"));
    if (viewParam) {
      navigate(basePath, true);
      openView(viewParam);
      return;
    }
    const formKey = form ? query.toString() : "";
    if (formKey !== s.formKey) { s.formKey = formKey; s.pendingFiles = []; s.formAnim = Boolean(form); }

    const scroll = detailScroll();
    root.innerHTML = `
      <div class="kpis${isIncome ? "" : " kpis-3"}" data-slot="kpis">${kpis().map(kpiCardHtml).join("")}</div>
      <article class="card" style="padding: 0">
        <div class="card-head list-card-head">
          <div class="list-card-left">
            <label class="search-box list-search">
              ${icon("search")}
              <input type="search" data-filter="q" placeholder="${isIncome ? "Tìm sản phẩm, mã đơn, mã xưởng / ship..." : "Tìm nội dung, bên nhận, ID hóa đơn..."}" value="${esc(s.q)}" />
            </label>
            <button class="btn ghost sm list-filter-btn${s.showFilters ? " active" : ""}${hasFilters ? " has-filter" : ""}" type="button" data-action="toggle-filters">
              ${icon("sliders-horizontal", 14)}
              <span>Bộ lọc</span>
              ${hasFilters ? '<span class="filter-active-dot"></span>' : ""}
              ${icon(s.showFilters ? "chevron-up" : "chevron-down", 12)}
            </button>
          </div>
          <div class="list-card-actions">
            ${isIncome ? `<button class="btn ghost sm etsy-btn" type="button" data-action="etsy-open">${icon("store")} Đồng bộ Etsy${store.etsyAuto?.enabled ? '<span class="etsy-auto-badge" title="Đang bật đồng bộ tự động">Tự động</span>' : ""}</button>` : ""}
            <button class="btn ghost sm" type="button" data-action="open-cats">${icon("tags")} ${isIncome ? "Nhóm sản phẩm" : "Loại chi"}</button>
            ${isIncome
              ? `<button class="btn ghost sm" type="button" data-action="open-status">${icon("circle-check")} Trạng thái</button>`
              : `<button class="btn ghost sm" type="button" data-action="open-scopes">${icon("map-pin")} Phạm vi</button>`}
            <button class="btn ghost sm" type="button" data-action="open-cols">${icon("columns-3")} Cột hiển thị</button>
            <button class="btn ghost sm" type="button" data-action="clear-filters">${icon("rotate-ccw")} Xóa bộ lọc</button>
            <button class="btn primary sm" type="button" data-action="new">
              ${icon("plus", 14)} ${isIncome ? "Thêm khoản thu" : "Thêm khoản chi"}
            </button>
          </div>
        </div>
        ${s.showFilters ? filtersHtml() : ""}
        <div data-slot="table">${tableHtml()}</div>
      </article>

      ${colsModalHtml()}
      ${catsModalHtml()}
      ${isIncome ? statusModalHtml() : ""}
      ${etsyModalHtml()}

      <div class="drawer-back${s.viewId ? " open" : ""}" data-close="view">
        <div data-slot="detail">${s.viewId ? recordDetailHtml(kind, viewRec, s.att, viewNav(), s.viewAnim) : ""}</div>
      </div>

      <div class="drawer-back${form ? " open" : ""}" data-close="form">
        <div>${form ? recordFormHtml(kind, form.rec, s.formAnim) : ""}</div>
      </div>`;
    const pickPanel = root.querySelector(".record-filters .rpt-pick-panel");
    if (pickPanel) {
      const over = pickPanel.getBoundingClientRect().right - (document.documentElement.clientWidth - 16);
      if (over > 0) pickPanel.style.left = `${-over}px`;
    }
    restoreDetailScroll(scroll);
    s.viewAnim = false;
    s.formAnim = false;

    if (form) refreshPending();
    applyCostDraft();
    bindRoot(root, {
      click: onClick, dblclick: onDblClick, change: onChange, input: onInput, submit: onSubmit,
      dragover: onDragOver, dragleave: onDragLeave, drop: onDrop,
    });
  }

  /** Vẽ lại bảng và các ô tổng (khi lọc / tìm kiếm / đổi trang). */
  function refreshTable() {
    root.querySelector('[data-slot="table"]').innerHTML = tableHtml();
    root.querySelector('[data-slot="kpis"]').innerHTML = kpis().map(kpiCardHtml).join("");
  }

  /** Vẽ lại danh sách file đang chọn để tải lên cùng form. */
  function refreshPending() {
    const slot = root.querySelector('[data-slot="pending"]');
    if (slot) slot.innerHTML = pendingFilesHtml(s.pendingFiles);
  }

  /** Vẽ lại panel chi tiết của khoản đang xem, giữ nguyên tiền xưởng / ship đang gõ dở và chỗ đang cuộn tới. */
  function refreshDetail() {
    const slot = root.querySelector('[data-slot="detail"]');
    if (!slot || !s.viewId) return;
    const scroll = detailScroll();
    slot.innerHTML = recordDetailHtml(kind, list().find((x) => x.id === s.viewId), s.att, viewNav(), false);
    applyCostDraft();
    restoreDetailScroll(scroll);
  }

  /**
   * Nhớ tiền xưởng / ship đang gõ dở (chưa bấm Lưu) để không mất khi panel chi tiết vẽ lại
   * (tải chứng từ lên, dữ liệu tải lại, sửa nhanh ô khác…). Chỉ áp dụng cho đúng khoản đang xem.
   */
  function rememberCostDraft(form) {
    s.costDraft = {
      id: s.viewId,
      values: Object.fromEntries(COST_DRAFT_FIELDS.map((name) => [name, form.elements[name]?.value ?? ""])),
    };
  }
  /** Điền lại tiền xưởng / ship đang gõ dở vào form sau khi panel chi tiết vẽ lại. */
  function applyCostDraft() {
    const d = s.costDraft;
    if (!d || d.id !== s.viewId) return;
    const form = root.querySelector('form[data-form="cost"]');
    if (!form) return;
    for (const [name, value] of Object.entries(d.values)) {
      if (form.elements[name]) form.elements[name].value = value;
    }
    refreshCcyLabels(form, "data-cost-ccy-label", form.elements.costCurrency.value);
    refreshCostSplit(form);
  }

  /** Vị trí đang cuộn của panel chi tiết, để vẽ lại (sau khi sửa nhanh, lưu, tải chứng từ…) vẫn giữ nguyên chỗ cũ. */
  function detailScroll() {
    const body = root?.querySelector('[data-slot="detail"] .drawer-body');
    return body && s.viewId ? { id: s.viewId, top: body.scrollTop } : null;
  }
  /** Cuộn panel chi tiết về vị trí đã nhớ bằng detailScroll (nếu vẫn là khoản đó). */
  function restoreDetailScroll(scroll) {
    if (!scroll || scroll.id !== s.viewId) return;
    const body = root.querySelector('[data-slot="detail"] .drawer-body');
    if (body) body.scrollTop = scroll.top;
  }

  /** Vị trí của khoản đang xem trong danh sách đang lọc (cho nút Trước / Sau). */
  function viewNav() {
    const ids = filtered().map((r) => r.id);
    return { ids, index: ids.indexOf(s.viewId), total: ids.length };
  }

  /** Mở panel chi tiết và tải danh sách chứng từ của bản ghi. */
  async function openView(id, animate = true) {
    if (s.costDraft?.id !== id) s.costDraft = null;
    s.viewId = id;
    s.viewAnim = animate;
    s.att = { id, loading: true, items: [] };
    render(root);
    await loadAttachments(id);
  }

  /**
   * Tải chứng từ của khoản `id` rồi vẽ lại panel chi tiết. Khoản chi gắn với khoản thu thì tải kèm chứng từ
   * của khoản thu đó để xem ngay tại đây.
   */
  async function loadAttachments(id) {
    const incomeId = isIncome ? null : list().find((x) => x.id === id)?.linkedIncomeId;
    const linkedJob = incomeId == null ? null : listAttachments("income", incomeId).then(
      (items) => ({ incomeId, items }), (e) => ({ incomeId, items: [], error: e.message }));
    try {
      const items = await listAttachments(kind, id);
      if (s.viewId === id) s.att = { id, items };
    } catch (e) {
      if (s.viewId === id) s.att = { id, items: [], error: e.message };
    }
    if (linkedJob) {
      const linked = await linkedJob;
      if (s.viewId === id) s.att = { ...s.att, linked };
    }
    refreshDetail();
  }

  /** Tải file lên làm chứng từ của khoản đang xem trong panel chi tiết. */
  async function uploadToDetail(files) {
    const ok = acceptFiles(files);
    if (!ok.length || !s.viewId) return;
    const id = s.viewId;
    s.att = { ...s.att, loading: true };
    refreshDetail();
    try {
      await uploadAttachments(kind, id, ok);
      toast(`Đã tải lên ${ok.length} chứng từ`);
    } catch (e) {
      toast(e.message);
    }
    await loadAttachments(id);
    reload();
  }

  /** Thêm file vào danh sách chờ tải lên cùng form (bỏ file sai định dạng / quá lớn). */
  function addPending(files) {
    s.pendingFiles = [...s.pendingFiles, ...acceptFiles(files)];
    refreshPending();
  }

  // ---- Kéo thả file vào vùng chứng từ (form hoặc chi tiết)
  /** Kéo file vào vùng chứng từ: tô sáng vùng thả. */
  function onDragOver(e) {
    const zone = e.target.closest("[data-drop]");
    if (!zone) return;
    e.preventDefault();
    zone.classList.add("is-dragover");
  }
  /** Kéo file ra khỏi vùng chứng từ: bỏ tô sáng. */
  function onDragLeave(e) {
    const zone = e.target.closest("[data-drop]");
    if (zone && !zone.contains(e.relatedTarget)) zone.classList.remove("is-dragover");
  }
  /** Thả file vào vùng chứng từ: ở form thì chờ lưu cùng form, ở panel chi tiết thì tải lên ngay. */
  function onDrop(e) {
    const zone = e.target.closest("[data-drop]");
    if (!zone) return;
    e.preventDefault();
    zone.classList.remove("is-dragover");
    if (zone.dataset.drop === "form") addPending(e.dataTransfer.files);
    else uploadToDetail(e.dataTransfer.files);
  }

  /**
   * Xử lý mọi cú bấm trong trang theo `data-action` / `data-close` của phần tử được bấm: bấm ra nền mờ để đóng
   * modal / form, bấm vào dòng để xem chi tiết, các nút lọc, phân trang, Etsy, chứng từ… Bỏ qua khi đang sửa trong ô.
   */
  function onClick(e) {
    if (e.target.closest(".cell-editor")) return;
    if (e.target.classList.contains("modal-back") || e.target.classList.contains("drawer-back")) {
      const which = e.target.dataset.close;
      if (which === "cols") { s.colsOpen = false; render(root); }
      else if (which === "cats") { s.catsOpen = false; s.catEditId = null; render(root); }
      else if (which === "status") { s.statusOpen = false; s.statusEditId = null; render(root); }
      else if (which === "etsy") { s.etsy.open = false; render(root); }
      else if (which === "view") { s.viewId = null; render(root); }
      else if (which === "form") closeForm();
      return;
    }
    if (s.pickOpen && !e.target.closest(".rpt-pick-wrap")) {
      s.pickOpen = false;
      render(root);
      return;
    }
    const el = e.target.closest("[data-action]");
    if (!el || !root.contains(el)) return;
    switch (el.dataset.action) {
      case "open-link": break;
      case "pick-toggle": s.pickOpen = !s.pickOpen; render(root); break;
      case "pick-close": s.pickOpen = false; render(root); break;
      case "pick-clear": setPicked([...s.cats], false); break;
      case "pick-save": saveCatGroup(); break;
      case "pick-all": {
        const ids = [...(isIncome ? ["none"] : []), ...cats().map((c) => String(c.id))];
        setPicked(ids, !ids.every((id) => s.cats.includes(id)));
        break;
      }
      case "toggle-filters": s.showFilters = !s.showFilters; render(root); break;
      case "set-filter": s[el.dataset.key] = el.dataset.value; s.page = 1; render(root); break;
      case "clear-filters":
        Object.assign(s, { q: "", cats: [], src: "", region: "", origin: "", status: "", check: "", from: "", to: "", page: 1, pickOpen: false });
        render(root);
        break;
      case "new": navigate(`${basePath}?new=1`); break;
      case "page": s.page = Number(el.dataset.page); refreshTable(); break;
      case "view": if (e.detail === 1) openView(Number(el.dataset.id)); break;
      case "view-prev":
      case "view-next": {
        const n = viewNav();
        const next = n.ids[n.index + (el.dataset.action === "view-next" ? 1 : -1)];
        if (next) openView(next, false);
        break;
      }
      case "pending-remove":
        s.pendingFiles = s.pendingFiles.filter((_, i) => i !== Number(el.dataset.index));
        refreshPending();
        break;
      case "att-delete": {
        const attId = Number(el.dataset.id);
        const recId = s.viewId;
        openConfirm(`Xóa chứng từ "${el.dataset.name}"? File sẽ bị xóa vĩnh viễn.`, async () => {
          try {
            await deleteAttachment(attId);
            toast("Đã xóa chứng từ");
          } catch (err) {
            toast(err.message);
          }
          await loadAttachments(recId);
          reload();
        }, { title: "Xóa chứng từ", okLabel: "Xóa chứng từ", note: "File chứng từ bị xóa sẽ không khôi phục được." });
        break;
      }
      case "etsy-open": openEtsy(); break;
      case "etsy-close": s.etsy.open = false; render(root); break;
      case "etsy-range": {
        [s.etsy.from, s.etsy.to] = etsyRange(el.dataset.range);
        if (s.etsy.status?.ready) loadEtsyOrders();
        else render(root);
        break;
      }
      case "etsy-import": importEtsy(); break;
      case "etsy-auto-run": runEtsyAuto(); break;
      case "etsy-disconnect":
        openConfirm("Ngắt kết nối tài khoản Etsy? Bạn có thể kết nối lại bất cứ lúc nào.", async () => {
          try { await etsyDisconnect(s.etsy.shopId); toast("Đã ngắt kết nối Etsy"); } catch (err) { toast(err.message); }
          await reload();
          openEtsy(s.etsy.shopId);
        }, { title: "Ngắt kết nối Etsy", okLabel: "Ngắt kết nối", icon: "link" });
        break;
      case "open-cats": s.catsOpen = true; s.catsMode = "category"; s.catEditId = null; render(root); break;
      case "open-scopes": s.catsOpen = true; s.catsMode = "scope"; s.catEditId = null; render(root); break;
      case "cats-close": s.catsOpen = false; s.catEditId = null; render(root); break;
      case "open-status": s.statusOpen = true; s.statusEditId = null; render(root); break;
      case "status-close": s.statusOpen = false; s.statusEditId = null; render(root); break;
      case "status-edit":
        s.statusEditId = Number(el.dataset.id);
        render(root);
        root.querySelector('[data-form="status-edit"] input')?.select();
        break;
      case "status-edit-cancel": s.statusEditId = null; render(root); break;
      case "status-default": {
        const st = ORDER_STATUSES.find((x) => x.id === Number(el.dataset.id));
        updateStatus(st.id, { isDefault: true }).then((ok) => ok && toast(`Đơn mới sẽ có trạng thái "${st.name}"`));
        break;
      }
      case "status-delete": {
        const st = ORDER_STATUSES.find((x) => x.id === Number(el.dataset.id));
        const used = Number(st?.used) || 0;
        openConfirm(`Xóa trạng thái "${st?.name}"?`, async () => {
          if (await removeStatus(st.id)) toast(`Đã xóa "${st.name}"`);
        }, {
          title: "Xóa trạng thái",
          note: used ? `${used} đơn đang ở trạng thái này sẽ chuyển sang trạng thái mặc định "${defaultStatus()?.name}".` : "",
        });
        break;
      }
      case "cat-edit":
        s.catEditId = Number(el.dataset.id);
        render(root);
        root.querySelector('[data-form="cat-edit"] input')?.select();
        break;
      case "cat-edit-cancel": s.catEditId = null; render(root); break;
      case "cat-delete": {
        const cat = catsList().find((c) => c.id === Number(el.dataset.id));
        const used = Number(cat?.used) || 0;
        openConfirm(`Xóa ${catsLabel()} "${cat?.name}"?`, async () => {
          if (await removeCategory(catsApiKind(), cat.id)) toast(`Đã xóa "${cat.name}"`);
        }, {
          title: `Xóa ${catsLabel()}`,
          note: s.catsMode === "scope" && used ? `${used} khoản chi đang dùng phạm vi này sẽ chuyển về để trống phạm vi.` : "",
        });
        break;
      }
      case "close-view": s.viewId = null; render(root); break;
      case "edit": {
        const id = s.viewId;
        const target = list().find((x) => x.id === id);
        if (isEtsyLocked(target)) { toast(ETSY_READONLY); break; }
        if (!isIncome && target?.checkedAt) { toast(CHECKED_READONLY); break; }
        s.viewId = null;
        navigate(`${basePath}?edit=${id}`);
        break;
      }
      case "delete": {
        const id = s.viewId;
        openConfirm(isIncome ? "Bạn có chắc muốn xóa khoản thu này?" : "Bạn có chắc muốn xóa khoản chi này?", () => {
          s.viewId = null;
          softDelete(kind, id);
        }, { note: TRASH_NOTE });
        break;
      }
      case "check": {
        const id = s.viewId;
        setExpenseChecked(id, true).then((ok) => ok && toast("Đã đánh dấu kiểm tra · khoản chi đã khóa"));
        break;
      }
      case "uncheck": {
        const id = s.viewId;
        setExpenseChecked(id, false).then((ok) => ok && toast("Đã bỏ kiểm tra · sửa được khoản chi"));
        break;
      }
      case "close-form": closeForm(formTarget()?.rec?.id); break;
      case "toggle-section": toggleFormSection(el); break;
      case "open-cols":
        s.draftCols = loadCols(kind);
        s.draftOrder = loadColOrder(kind);
        s.colsOpen = true;
        render(root);
        break;
      case "cols-all": s.draftCols = Object.fromEntries(colDefs(kind).map((c) => [c.id, true])); render(root); break;
      case "cols-none": s.draftCols = Object.fromEntries(colDefs(kind).map((c) => [c.id, Boolean(c.lock)])); render(root); break;
      case "col-move": {
        const order = [...s.draftOrder];
        const from = order.indexOf(el.dataset.id);
        const to = from + Number(el.dataset.step);
        if (from >= 0 && to >= 0 && to < order.length) {
          [order[from], order[to]] = [order[to], order[from]];
          s.draftOrder = order;
        }
        render(root);
        break;
      }
      case "cols-default":
        localStorage.removeItem("fm_cols_v3_" + kind);
        localStorage.removeItem("fm_col_order_v3_" + kind);
        s.cols = defaultColMap(kind);
        s.colOrder = colDefs(kind).map((c) => c.id);
        s.colsOpen = false;
        render(root);
        break;
      case "cols-cancel": s.colsOpen = false; render(root); break;
      case "cols-apply":
        saveCols(kind, s.draftCols, s.draftOrder);
        s.cols = s.draftCols;
        s.colOrder = s.draftOrder;
        s.colsOpen = false;
        render(root);
        break;
    }
  }

  /**
   * Xử lý ô chọn / ô nhập đổi giá trị: loại tiền đang xem, ô "Lưu bằng", cột hiển thị, số dòng / trang
   * (đưa về 1 – MAX_PAGE_SIZE nếu sai), bộ lọc… Ô gõ ngày chỉ áp dụng khi gõ xong (xem app.js).
   */
  function onChange(e) {
    const t = e.target;
    const draftForm = t.closest?.('form[data-form="cost"]');
    if (draftForm) rememberCostDraft(draftForm);
    if (t.classList.contains("date-text")) return;
    if (t.dataset.pick !== undefined) { setPicked([t.dataset.pick], t.checked); return; }
    if (t.dataset.pickGroup) {
      const own = new Set(cats().map((c) => String(c.id)));
      const g = CATEGORY_GROUPS.find((x) => String(x.id) === t.dataset.pickGroup);
      setPicked((g?.categoryIds || []).map(String).filter((id) => own.has(id)), t.checked);
      return;
    }
    if (t.dataset.action === "ccy") { setCcy(t.value); return; }
    if (t.name === "currency" && t.closest("form.record-form")) { refreshCcyLabels(t.form, "data-ccy-label", t.value); return; }
    if (t.dataset.etsyShop !== undefined) { openEtsy(Number(t.value)); return; }
    if (t.dataset.action === "set-status") {
      const id = s.viewId;
      setIncomeStatus(id, Number(t.value)).then((ok) => ok && toast("Đã đổi trạng thái đơn"));
      return;
    }
    if (t.dataset.statusColor) {
      updateStatus(Number(t.dataset.statusColor), { color: t.value });
      return;
    }
    if (t.dataset.action === "set-currency") {
      const rec = list().find((x) => x.id === s.viewId);
      if (rec) commitEdit(rec, "currency", t.value);
      return;
    }
    if (t.name === "costCurrency") {
      refreshCcyLabels(t.form, "data-cost-ccy-label", t.value);
      refreshCostSplit(t.form);
      return;
    }
    if (t.dataset.col) { s.draftCols = { ...s.draftCols, [t.dataset.col]: t.checked }; return; }
    if (t.dataset.pageSize !== undefined) {
      const n = Math.round(Number(t.value));
      s.pageSize = Number.isFinite(n) && n >= 1 ? Math.min(n, MAX_PAGE_SIZE) : PAGE_SIZE;
      localStorage.setItem("fm_page_size_" + kind, String(s.pageSize));
      s.page = 1;
      refreshTable();
      return;
    }
    if (t.dataset.etsyPick !== undefined) {
      if (t.checked) s.etsy.selected.add(t.dataset.etsyPick);
      else s.etsy.selected.delete(t.dataset.etsyPick);
      render(root);
      return;
    }
    if (t.dataset.etsyAll !== undefined) {
      const selectable = (s.etsy.orders || []).filter((o) => !o.imported).map((o) => o.receiptId);
      s.etsy.selected = new Set(t.checked ? selectable : []);
      render(root);
      return;
    }
    if (t.dataset.fxMonth) { saveEtsyRate(t.dataset.fxMonth, t.value.trim()); return; }
    if (t.dataset.etsyAuto !== undefined || t.dataset.etsyInterval !== undefined) {
      const box = t.closest(".etsy-auto");
      saveEtsyAuto(box.querySelector("[data-etsy-auto]").checked, Number(box.querySelector("[data-etsy-interval]").value));
      return;
    }
    if (t.closest('[data-form="etsy-load"]')) { s.etsy[t.name] = t.value; render(root); return; }
    if (t.dataset.upload) {
      if (t.dataset.upload === "form") addPending(t.files);
      else uploadToDetail(t.files);
      t.value = "";
      return;
    }
    const key = t.dataset.filter;
    if (key && key !== "q") {
      s[key] = t.value;
      s.page = 1;
      render(root);
    }
  }

  /**
   * Xử lý khi đang gõ: tìm kiếm, nhớ tiền xưởng / ship gõ dở, và tự tính trong form tiền sau thuế, thành tiền,
   * phần trước thuế / thuế của tiền xưởng / ship.
   */
  function onInput(e) {
    const t = e.target;
    const draftForm = t.closest?.('form[data-form="cost"]');
    if (draftForm) rememberCostDraft(draftForm);
    if (t.dataset.filter === "q") {
      s.q = t.value;
      s.page = 1;
      refreshTable();
      return;
    }
    const costForm = t.closest('form.record-form, form[data-form="cost"]');
    if (costForm && (t.name === "costAmount" || t.name === "costTax")) refreshCostSplit(costForm);
    const form = t.closest("form.record-form");
    if (form && (t.name === "amount" || t.name === "taxPercent")) {
      const amount = form.elements.amount.value;
      form.elements.amountAfterTax.value = amount === "" ? "" : afterTax(amount, form.elements.taxPercent.value);
    }
    if (form?.elements.subtotal && (t.name === "itemTotal" || t.name === "discountAmount")) {
      const item = form.elements.itemTotal.value;
      if (item !== "") form.elements.subtotal.value = round2(Number(item) - (Number(form.elements.discountAmount.value) || 0));
    }
  }

  /**
   * Xử lý gửi form: thêm / đổi tên danh mục, lưu tiền xưởng / ship ở panel chi tiết, hoặc lưu form thêm / sửa khoản.
   * Khoản thu lưu xong mới lưu tiền xưởng / ship (chỉ khi có nhập, hoặc khi bỏ số đã có), rồi mở chi tiết khoản vừa lưu.
   */
  async function onSubmit(e) {
    const form = e.target;
    if (form.dataset.form === "etsy-load") {
      e.preventDefault();
      s.etsy.from = form.elements.from.value;
      s.etsy.to = form.elements.to.value;
      loadEtsyOrders();
      return;
    }
    if (form.dataset.form === "status-add" || form.dataset.form === "status-edit") {
      e.preventDefault();
      const name = form.elements.name.value.trim();
      if (!name) return;
      if (form.dataset.form === "status-add") {
        if (await addStatus(name, form.elements.color.value)) toast(`Đã thêm trạng thái "${name}"`);
      } else {
        s.statusEditId = null;
        if (await updateStatus(Number(form.dataset.id), { name })) toast(`Đã đổi tên thành "${name}"`);
        else render(root);
      }
      return;
    }
    const catForm = form.dataset.form;
    if (catForm === "cat-add" || catForm === "cat-edit") {
      e.preventDefault();
      const name = form.elements.name.value.trim();
      if (!name) return;
      if (catForm === "cat-add") {
        if (await addCategory(catsApiKind(), name)) toast(`Đã thêm "${name}"`);
      } else {
        s.catEditId = null;
        if (await renameCategory(catsApiKind(), Number(form.dataset.id), name)) toast(`Đã đổi tên thành "${name}"`);
        else render(root);
      }
      return;
    }
    if (form.dataset.form === "cost") {
      e.preventDefault();
      const btn = form.querySelector('button[type="submit"]');
      btn.disabled = true;
      if (await saveCost(s.viewId, costInputOf(form))) {
        s.costDraft = null;
        await reload();
      } else btn.disabled = false;
      return;
    }
    if (!form.matches("form.record-form")) return;
    e.preventDefault();
    const rec = formTarget()?.rec;
    const fd = new FormData(form);
    const submitBtn = form.querySelector('button[type="submit"]');
    submitBtn.disabled = true;
    const payload = isIncome ? incomePayload(fd, store.ccy) : expensePayload(fd, store.ccy);
    if (isIncome) {
      payload.categoryId = await resolveProductGroup(fd.get("productGroup"));
      if (payload.categoryId === undefined) { submitBtn.disabled = false; return; }
    }
    const cost = isIncome ? costInputOf(form) : null;
    const saved = await saveRecord(kind, { ...payload, source: rec?.source || "MANUAL" }, rec?.id, s.pendingFiles);
    if (saved && cost && (cost.amount > 0 || (rec && costOf(rec, store.allExpenses).items.length))) {
      if (await saveCost(saved.id, cost)) await reload();
    }
    if (saved) {
      s.pendingFiles = [];
      closeForm(saved.id);
    } else {
      submitBtn.disabled = false;
    }
  }

  // ---------------------------------------------------------------- Sửa nhanh: nhấp đúp vào trường trong panel chi tiết
  const MONEY_FIELDS = ["amount", "itemTotal", "discountAmount", "shippingAmount", "taxAmount"];
  const REQUIRED_FIELDS = ["date", "description", "categoryId", "amount"];

  /** Loại tiền của ô sửa số tiền: loại tiền đã lưu của khoản (tiền xưởng / ship: của khoản chi gắn kèm). */
  function editCcy(r, field) {
    if (field === "cost") return costOf(r, store.allExpenses).items[0]?.currency || store.ccy;
    return r.currency;
  }

  /** Giá trị ban đầu của ô sửa; số tiền là số đã lưu, theo loại tiền đã lưu (không quy đổi). */
  function editValue(r, field) {
    const v = field === "date" ? r[dateKey] : r[field];
    if (field === "categoryId" && isIncome) return r.categoryId == null ? "" : catName(cats(), r.categoryId);
    if (MONEY_FIELDS.includes(field)) return r.orig[field] === 0 || r.orig[field] ? String(r.orig[field]) : "";
    if (field === "cost") {
      const linked = costOf(r, store.allExpenses).items[0];
      return linked?.orig.amountAfterTax ? String(linked.orig.amountAfterTax) : "";
    }
    if (field === "currency") return r.currency;
    return v == null ? "" : String(v);
  }

  /** HTML ô sửa nhanh cho trường `field` (ô chọn, ô ngày, ô số tiền kèm chữ loại tiền…). */
  function editorHtml(r, field) {
    const v = esc(editValue(r, field));
    const num = (extra = "") => `<input class="cell-editor" type="number" step="0.01" min="0" value="${v}" ${extra}/>`;
    switch (field) {
      case "date": return `<input class="cell-editor" type="date" value="${v}" />`;
      case "categoryId": return isIncome
        ? `<input class="cell-editor" list="product-groups" autocomplete="off" value="${v}" placeholder="Để trống = ${NO_GROUP}" />${productGroupListHtml()}`
        : `<select class="cell-editor">${optionsHtml(cats().map((c) => [c.id, c.name]), r.categoryId)}</select>`;
      case "saleRegion": return `<select class="cell-editor">${optionsHtml([["", "—"], ["IN_EU", "Trong EU"], ["OUTSIDE_EU", "Ngoài EU"]], r.saleRegion)}</select>`;
      case "originScope": return `<select class="cell-editor">${optionsHtml([["", "—"], ...SCOPES.map((x) => [x.id, x.name])], r.originScope)}</select>`;
      case "productQty": return `<input class="cell-editor" type="number" min="1" step="1" value="${v}" />`;
      case "taxPercent": return num('max="100" placeholder="%"');
      case "note": return `<textarea class="cell-editor" rows="3">${v}</textarea>`;
      default:
        return MONEY_FIELDS.includes(field) || field === "cost"
          ? `${num(`placeholder="${editCcy(r, field)}"`)}<span class="cell-editor-ccy" translate="no">${editCcy(r, field)}</span>`
          : `<input class="cell-editor" value="${v}" />`;
    }
  }

  /**
   * Lý do không sửa nhanh được trường `field` của khoản `r` (chuỗi rỗng = sửa được).
   * Tiền xưởng / ship sửa được cả với đơn Etsy (backend kiểm tra khóa sổ theo ngày chi). Đơn Etsy chỉ sửa được
   * số tiền, % thuế và nhóm sản phẩm (Etsy không có nhóm sản phẩm); tên, ngày, mã đơn… giữ đúng như Etsy.
   * Khoản chi đã kiểm tra (và tiền xưởng / ship gắn với khoản chi đã kiểm tra) không sửa được cho tới khi bỏ kiểm tra.
   */
  function editBlock(r, field) {
    if (!field) return "Cột này tự tính, không sửa trực tiếp được.";
    if (field === "cost") return costOf(r, store.allExpenses).items[0]?.checkedAt ? "Tiền xưởng / ship đã kiểm tra nên đang khóa. Bỏ kiểm tra ở trang Khoản chi để sửa." : "";
    const etsyEditable = MONEY_FIELDS.includes(field) || field === "taxPercent" || (isIncome && field === "categoryId");
    if (isEtsyLocked(r) && !etsyEditable) return ETSY_READONLY;
    if (isLocked(r[dateKey])) return lockMessage(r[dateKey]);
    if (!isIncome && r.checkedAt) return CHECKED_READONLY;
    return "";
  }

  /** Biến `container` (giá trị của một dòng trong panel) thành ô nhập. Enter / bấm ra ngoài = lưu, Esc = hủy. */
  function startEdit(container, r, field) {
    const block = editBlock(r, field);
    if (block) { toast(block); return; }
    container.innerHTML = editorHtml(r, field);
    const editor = container.querySelector(".cell-editor");
    editor.focus();
    try { editor.select?.(); } catch { /* ô ngày / chọn không hỗ trợ select() */ }
    let done = false;
    const finish = (save) => {
      if (done) return;
      done = true;
      if (save) commitEdit(r, field, editor.value.trim());
      else cancelEdit();
    };
    editor.addEventListener("keydown", (e) => {
      if (e.key === "Escape") { e.preventDefault(); finish(false); }
      else if (e.key === "Enter" && !(editor.tagName === "TEXTAREA" && e.shiftKey)) { e.preventDefault(); finish(true); }
    });
    editor.addEventListener("blur", () => finish(true));
    if (editor.tagName === "SELECT") editor.addEventListener("change", () => finish(true));
  }

  /** Hủy sửa nhanh: vẽ lại bảng và panel chi tiết như cũ. */
  function cancelEdit() {
    refreshTable();
    refreshDetail();
  }

  /**
   * Lưu giá trị sửa nhanh `raw` của trường `field` (không đổi gì thì thôi). Trường bắt buộc không được để trống
   * (trừ nhóm sản phẩm của khoản thu). Đổi "Lưu bằng" giữ nguyên các số đã gõ, chỉ đổi loại tiền; sửa số tiền thì
   * lưu theo số và loại tiền đã lưu — loại tiền chỉ đổi khi người dùng chọn ở dòng "Lưu bằng".
   */
  async function commitEdit(r, field, raw) {
    if (raw === editValue(r, field)) { cancelEdit(); return; }
    if (REQUIRED_FIELDS.includes(field) && !(isIncome && field === "categoryId") && raw === "") { toast("Trường này bắt buộc, không được để trống."); cancelEdit(); return; }
    if (field === "cost") {
      const linked = costOf(r, store.allExpenses).items[0];
      const date = linked?.expenseDate || r[dateKey];
      const ok = await saveCost(r.id, {
        amount: typedMoney(raw) ?? 0,
        currencyCode: editCcy(r, field),
        taxPercent: linked ? Number(linked.taxPercent) || 0 : r.saleRegion === "IN_EU" ? 19 : 0,
        invoiceId: linked?.invoiceId || "",
        payee: linked?.recipient || "",
        originScope: linked?.originScope || "",
        date,
      });
      if (ok) await reload(); else cancelEdit();
      return;
    }
    if (field === "currency") {
      if (!(await saveRecord(kind, { ...r, ...origMoney(r), currency: raw }, r.id))) cancelEdit();
      return;
    }
    let value = raw;
    const money = origMoney(r);
    if (MONEY_FIELDS.includes(field)) value = field === "amount" ? typedMoney(raw) ?? 0 : typedMoney(raw);
    else if (field === "taxPercent") value = Number(raw || 0);
    else if (field === "productQty") value = raw ? Math.max(1, Math.round(Number(raw))) : null;
    else if (field === "categoryId") {
      value = isIncome ? await resolveProductGroup(raw) : Number(raw);
      if (value === undefined) { cancelEdit(); return; }
    }
    const next = { ...r, ...money, [field === "date" ? dateKey : field]: value };
    next.amountAfterTax = afterTax(next.amount, next.taxPercent);
    if (!(await saveRecord(kind, next, r.id))) cancelEdit();
  }

  /** Nhấp đúp vào một dòng sửa được trong panel chi tiết để bắt đầu sửa nhanh. */
  function onDblClick(e) {
    if (e.target.closest(".cell-editor, a")) return;
    const dr = e.target.closest(".dr-row[data-edit]");
    const rec = s.viewId ? list().find((x) => x.id === s.viewId) : null;
    if (dr && rec) {
      window.getSelection()?.removeAllRanges();
      startEdit(dr.querySelector(".dr-value"), rec, dr.dataset.edit);
    }
  }

  /** Lưu tiền xưởng / tiền ship của khoản thu `incomeId`. Trả về true nếu thành công. */
  async function saveCost(incomeId, cost) {
    if (!incomeId || !cost) return false;
    try {
      await setIncomeCost(incomeId, cost);
      toast(cost.amount > 0 ? "Đã lưu tiền xưởng / tiền ship (đã thêm vào Khoản chi)" : "Đã bỏ tiền xưởng / tiền ship của khoản thu");
      return true;
    } catch (err) {
      toast(err.message);
      return false;
    }
  }

  return {
    init() {
      s = {
        q: "", cats: [], pickOpen: false, src: "", region: "", origin: "", status: "", check: "", from: "", to: "", page: 1, pageSize: loadPageSize(kind),
        showFilters: false, cols: loadCols(kind), colOrder: loadColOrder(kind),
        colsOpen: false, draftCols: {}, draftOrder: [], viewId: null, costDraft: null,
        att: null, pendingFiles: [], formKey: "", catsOpen: false, catsMode: "category", catEditId: null, viewAnim: false, formAnim: false,
        statusOpen: false, statusEditId: null,
        etsy: { open: false, shopId: null, from: "", to: "", orders: null, selected: new Set(), rates: {} },
      };
    },
    render,
    destroy() {},
    /** Áp bộ lọc từ `params` mà không đổi địa chỉ (trang Thu & chi dùng). */
    applyFilters: (params) => applyQueryFilters(params),
    /** Số khoản đang hiện theo bộ lọc hiện tại. */
    count: () => filtered().length,
  };
}

/** Trang Khoản thu và trang Khoản chi dùng chung một khuôn. */
const IncomesPage = createRecordsPage("income");
const ExpensesPage = createRecordsPage("expense");

/**
 * Trang Thu & chi (#/ledger): một tab trình duyệt có 2 tab con Khoản thu / Khoản chi dùng chung bộ lọc nhận từ địa
 * chỉ (trang Báo cáo mở tới đây khi bấm số liệu liên quan cả thu lẫn chi, vì trình duyệt chỉ cho mở 1 tab mỗi lần
 * bấm). Mỗi tab con là chính trang Khoản thu / Khoản chi; thêm, sửa khoản thì chuyển sang trang riêng đó.
 */
const LedgerPage = {
  tab: "inc",

  /** Khởi tạo lại 2 trang con và về tab Khoản thu. */
  init() {
    IncomesPage.init();
    ExpensesPage.init();
    this.tab = "inc";
  },

  /**
   * Vẽ thanh tab con rồi vẽ trang con đang chọn vào khung bên dưới. Địa chỉ có bộ lọc thì áp cho cả hai trang con
   * một lần rồi bỏ bộ lọc khỏi địa chỉ (giữ tab); `tab=exp` mở sẵn tab Khoản chi.
   */
  render(root, q) {
    if (q?.get("tab") === "exp" || q?.get("tab") === "inc") this.tab = q.get("tab");
    if (q && IncomesPage.applyFilters(q)) {
      ExpensesPage.applyFilters(q);
      navigate(`/ledger?tab=${this.tab}`, true);
      return;
    }
    const tabs = [["inc", "Khoản thu", IncomesPage], ["exp", "Khoản chi", ExpensesPage]];
    root.innerHTML = `
      <div class="ledger-tabs" role="tablist">
        ${tabs.map(([key, label, page]) => `
          <button type="button" role="tab" class="ledger-tab${this.tab === key ? " on" : ""}" data-ledger-tab="${key}" aria-selected="${this.tab === key}">
            ${icon(key === "inc" ? "trending-up" : "trending-down", 15)} ${label} <span class="ledger-count">${page.count()}</span>
          </button>`).join("")}
      </div>
      <div data-slot="ledger"></div>`;
    root.onclick = (e) => {
      const btn = e.target.closest("[data-ledger-tab]");
      if (!btn || btn.dataset.ledgerTab === this.tab) return;
      this.tab = btn.dataset.ledgerTab;
      history.replaceState(null, "", `#/ledger?tab=${this.tab}`);
      this.render(root);
    };
    const page = this.tab === "exp" ? ExpensesPage : IncomesPage;
    page.render(root.querySelector('[data-slot="ledger"]'), new URLSearchParams());
  },

  /** Không giữ gì cần dọn. */
  destroy() {},
};
