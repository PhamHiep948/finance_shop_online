// Ô chọn shop đang xem trên thanh trên cùng và hộp "Quản lý shop": thêm shop, đổi tên / màu, nhập key Etsy, kết nối / ngắt kết nối, xóa.

/** Màu gợi ý cho shop mới (lần lượt theo số shop đã có). */
const SHOP_COLORS = ["#F1641E", "#2563EB", "#16A34A", "#7C3AED", "#DB2777", "#0891B2", "#D97706", "#475569"];

/**
 * Trạng thái hộp Quản lý shop: `open`, `editId` (id shop đang mở form sửa, "new" = form thêm shop), `busy` (đang lưu,
 * khóa nút để không bấm hai lần).
 */
const shopsUi = { open: false, editId: null, busy: false };

/**
 * Vẽ ô chọn shop trên thanh trên cùng: "Tất cả shop", từng shop, "Không thuộc shop", và nút mở Quản lý shop. Chưa có
 * shop nào thì chỉ có nút "Thêm shop".
 */
function renderShopPicker() {
  const el = document.getElementById("shop-picker");
  if (!el) return;
  if (!SHOPS.length) {
    el.innerHTML = `<button type="button" class="workspace-tool-btn shop-manage-btn" data-open-shops title="Thêm shop và key Etsy">${icon("store", 16)}<span>Thêm shop</span></button>`;
    return;
  }
  const shop = viewedShop();
  el.innerHTML = `
    <label class="shop-pick${store.shop ? " is-active" : ""}" title="Shop đang xem: lọc Tổng quan, Báo cáo, Khoản thu / chi">
      <span class="shop-dot" style="--st: ${shop ? statusColor(shop.color) : "transparent"}" aria-hidden="true"></span>
      <select data-shop-view aria-label="Shop đang xem">${optionsHtml([["", "Tất cả shop"], ...SHOPS.map((x) => [x.id, x.name]), ["none", "Không thuộc shop"]], store.shop)}</select>
    </label>
    <button type="button" class="workspace-tool-btn shop-manage-btn" data-open-shops title="Quản lý shop">${icon("settings", 16)}</button>`;
}

/** Mở hộp Quản lý shop; `editId` = mở sẵn form sửa của shop đó ("new" = form thêm shop). */
function openShopsModal(editId = null) {
  shopsUi.open = true;
  shopsUi.editId = editId ?? (SHOPS.length ? null : "new");
  renderShopsModal();
}

/** Đóng hộp Quản lý shop. */
function closeShopsModal() {
  shopsUi.open = false;
  shopsUi.editId = null;
  renderShopsModal();
}

/** Câu tình trạng key / kết nối Etsy của shop. */
function shopEtsyText(x) {
  if (!x.configured) return '<span class="shop-state warn">Chưa nhập key Etsy</span>';
  if (!x.connected) return `<span class="shop-state">Đã nhập key <code translate="no">${esc(x.apiKeyHint || "")}</code> · chưa kết nối Etsy</span>`;
  return `<span class="shop-state ok">Đã kết nối Etsy${x.etsyShopId ? ` · shop <code translate="no">${esc(x.etsyShopId)}</code>` : ""}</span>`;
}

/**
 * Form thêm / sửa shop. Key không bao giờ tải về trình duyệt: khi sửa, ô key để trống nghĩa là giữ key đã lưu (ô hiện
 * 4 ký tự cuối để nhận ra). Mã shop Etsy để trống thì tự lấy khi kết nối.
 */
function shopFormHtml(x) {
  const isNew = !x;
  const color = x?.color || SHOP_COLORS[SHOPS.length % SHOP_COLORS.length];
  return `
    <form class="shop-form" data-shop-form="${isNew ? "new" : x.id}" autocomplete="off">
      <div class="shop-form-grid">
        <label class="shop-form-name"><span>Tên shop <span class="req">*</span></span>
          <span class="shop-form-namebox">
            <input type="color" class="status-color" name="color" value="${esc(statusColor(color))}" aria-label="Màu nhãn shop" />
            <input name="name" required maxlength="150" value="${esc(x?.name || "")}" placeholder="VD: Mina Flowers" translate="no" />
          </span>
        </label>
        <label><span>Keystring (API key)</span>
          <input name="apiKey" spellcheck="false" placeholder="${x?.configured ? `Đã lưu ${esc(x.apiKeyHint || "")} · để trống = giữ nguyên` : "Keystring của app Etsy"}" translate="no" />
        </label>
        <label><span>Shared Secret</span>
          <input name="sharedSecret" type="password" spellcheck="false" placeholder="${x?.configured ? "Đã lưu · để trống = giữ nguyên" : "Shared Secret của app Etsy"}" />
        </label>
        <label><span>Mã shop Etsy <span class="muted">(không bắt buộc)</span></span>
          <input name="etsyShopId" inputmode="numeric" pattern="[0-9]*" maxlength="20" value="${esc(x?.manualEtsyShopId || "")}" placeholder="Để trống = tự lấy khi kết nối" translate="no" />
        </label>
      </div>
      <p class="shop-form-hint muted">${icon("info", 13)}<span>Lấy Keystring và Shared Secret ở etsy.com/developers/your-apps. Trong app Etsy, mục Callback URLs phải có
        <code translate="no">${esc(`${API_BASE}/api/v1/etsy/callback`)}</code>. Đổi sang key khác thì cần bấm "Kết nối Etsy" lại.</span></p>
      <div class="shop-form-actions">
        <button class="btn secondary sm" type="button" data-shop-cancel>Hủy</button>
        <button class="btn primary sm" type="submit"${shopsUi.busy ? " disabled" : ""}>${isNew ? `${icon("plus", 14)} Thêm shop` : "Lưu"}</button>
      </div>
    </form>`;
}

/** Một dòng shop trong hộp Quản lý shop: màu, tên, số khoản, tình trạng Etsy và các nút; đang sửa thì hiện form. */
function shopRowHtml(x) {
  if (String(shopsUi.editId) === String(x.id)) return `<div class="shop-row is-editing">${shopFormHtml(x)}</div>`;
  const connect = x.connected
    ? `<button class="btn ghost sm" type="button" data-shop-disconnect="${x.id}">Ngắt kết nối</button>`
    : x.configured ? `<a class="btn primary sm" href="${esc(etsyConnectUrl(x.id))}">${icon("link", 14)} Kết nối Etsy</a>` : "";
  return `
    <div class="shop-row">
      <input type="color" class="status-color" data-shop-color="${x.id}" value="${esc(statusColor(x.color))}" title="Đổi màu nhãn" aria-label="Màu của ${esc(x.name)}" />
      <div class="shop-row-main">
        <div class="shop-row-title">${shopBadgeHtml(x.id, "", true)}<span class="muted">${x.used} khoản</span></div>
        ${shopEtsyText(x)}
      </div>
      <div class="shop-row-actions">
        ${connect}
        <button class="icon-ghost" type="button" data-shop-edit="${x.id}" title="Sửa tên / key">${icon("pencil", 15)}</button>
        <button class="icon-ghost danger" type="button" data-shop-delete="${x.id}"${x.used ? ' disabled title="Shop còn khoản thu / chi, không xóa được"' : ' title="Xóa shop"'}>${icon("trash-2", 15)}</button>
      </div>
    </div>`;
}

/** Vẽ hộp Quản lý shop vào vùng riêng gắn ở body (không mất khi trang vẽ lại). */
function renderShopsModal() {
  const host = document.getElementById("shops-modal-root");
  if (!host) return;
  if (!shopsUi.open) { host.innerHTML = ""; return; }
  host.innerHTML = `
    <div class="modal-back open" data-shops-back>
      <div class="modal shops-modal" role="dialog" aria-label="Quản lý shop">
        <div class="etsy-head">
          <h3>${icon("store", 18)} Quản lý shop</h3>
          <button class="icon-ghost" type="button" aria-label="Đóng" data-shops-close>${icon("x")}</button>
        </div>
        <p class="muted shops-intro">Mỗi shop dùng key app Etsy riêng. Đơn và phí quảng cáo đồng bộ về sẽ gắn với shop đó;
          chọn shop ở thanh trên cùng để xem Tổng quan, Báo cáo, Khoản thu / chi của từng shop.</p>
        <div class="shop-list">${SHOPS.map(shopRowHtml).join("") || '<div class="etsy-empty">Chưa có shop nào.</div>'}</div>
        ${shopsUi.editId === "new"
          ? `<div class="shop-row is-editing">${shopFormHtml(null)}</div>`
          : `<button class="btn ghost sm shop-add-btn" type="button" data-shop-edit="new">${icon("plus", 14)} Thêm shop</button>`}
      </div>
    </div>`;
  if (shopsUi.editId) host.querySelector('.shop-row.is-editing input[name="name"]')?.focus();
}

/**
 * Lưu form thêm / sửa shop. Khi sửa chỉ gửi key nếu có gõ (để trống = giữ nguyên); mã shop Etsy luôn gửi (để trống =
 * bỏ mã đã điền). Lưu xong thì đóng form.
 */
async function submitShopForm(form) {
  const fd = new FormData(form);
  const id = form.dataset.shopForm;
  const body = {
    name: String(fd.get("name") || "").trim(),
    color: fd.get("color"),
    etsyShopId: String(fd.get("etsyShopId") || "").trim(),
  };
  const apiKey = String(fd.get("apiKey") || "").trim();
  const sharedSecret = String(fd.get("sharedSecret") || "").trim();
  if (apiKey) body.apiKey = apiKey;
  if (sharedSecret) body.sharedSecret = sharedSecret;
  shopsUi.busy = true;
  renderShopsModal();
  const saved = id === "new" ? await addShop(body) : await updateShop(Number(id), body);
  shopsUi.busy = false;
  if (saved) {
    shopsUi.editId = null;
    toast(id === "new" ? `Đã thêm shop ${saved.name}` : `Đã lưu shop ${saved.name}`);
  }
  renderShopsModal();
}

/** Gắn sự kiện: ô chọn shop trên thanh trên cùng, các nút mở hộp ở mọi trang, và các nút / form trong hộp. */
function initShops() {
  const host = document.createElement("div");
  host.id = "shops-modal-root";
  document.body.appendChild(host);

  document.addEventListener("change", (e) => {
    const t = e.target;
    if (t.matches?.("[data-shop-view]")) setShop(t.value);
    if (t.matches?.("[data-shop-color]")) updateShop(Number(t.dataset.shopColor), { color: t.value });
  });
  document.addEventListener("click", (e) => {
    const open = e.target.closest?.("[data-open-shops]");
    if (open) { openShopsModal(open.dataset.openShops ? Number(open.dataset.openShops) : null); return; }
    if (!shopsUi.open) return;
    const t = e.target;
    if (t.matches("[data-shops-back]") || t.closest("[data-shops-close]")) { closeShopsModal(); return; }
    if (t.closest("[data-shop-cancel]")) { shopsUi.editId = null; renderShopsModal(); return; }
    const editBtn = t.closest("[data-shop-edit]");
    if (editBtn) { shopsUi.editId = editBtn.dataset.shopEdit === "new" ? "new" : Number(editBtn.dataset.shopEdit); renderShopsModal(); return; }
    const del = t.closest("[data-shop-delete]");
    if (del && !del.disabled) {
      const shop = shopById(del.dataset.shopDelete);
      openConfirm(`Xóa shop "${shop?.name}"? Key Etsy đã lưu của shop cũng bị xóa.`, async () => {
        if (await removeShop(shop.id)) toast(`Đã xóa shop ${shop.name}`);
      }, { title: "Xóa shop", okLabel: "Xóa shop" });
      return;
    }
    const disc = t.closest("[data-shop-disconnect]");
    if (disc) {
      const shop = shopById(disc.dataset.shopDisconnect);
      openConfirm(`Ngắt kết nối Etsy của shop "${shop?.name}"? Key vẫn được giữ, bấm "Kết nối Etsy" để kết nối lại.`, async () => {
        try {
          await etsyDisconnect(shop.id);
          toast("Đã ngắt kết nối Etsy");
        } catch (err) {
          toast(err.message);
        }
        await reload();
      }, { title: "Ngắt kết nối Etsy", okLabel: "Ngắt kết nối", icon: "link" });
    }
  });
  document.addEventListener("submit", (e) => {
    const form = e.target.closest?.("[data-shop-form]");
    if (!form) return;
    e.preventDefault();
    submitShopForm(form);
  });
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && shopsUi.open && !document.getElementById("confirm-modal")?.classList.contains("open")) closeShopsModal();
  });
  onStoreChange(renderShopPicker);
  onStoreChange(() => { if (shopsUi.open && !shopsUi.busy && !shopsUi.editId) renderShopsModal(); });
  renderShopPicker();
}
