// Khung giao diện (sidebar, topbar, hộp xác nhận, toast), điều hướng theo hash (#/dashboard...), ô gõ ngày dùng chung
// và khởi động app (tải dữ liệu, tỷ giá, hỏi đồng bộ Etsy mỗi phút).
/** Các mục menu bên trái: đường dẫn, tên, biểu tượng. */
const NAV_ITEMS = [
  { to: "/dashboard", label: "Tổng quan", icon: "layout-dashboard" },
  { to: "/incomes", label: "Khoản thu", icon: "trending-up" },
  { to: "/expenses", label: "Khoản chi", icon: "trending-down" },
  { to: "/reports", label: "Báo cáo", icon: "pie-chart" },
  { to: "/etsy-stats", label: "Sản phẩm & Quảng cáo", icon: "eye" },
  { to: "/translations", label: "Bản dịch", icon: "languages" },
  { to: "/fx", label: "Tỷ giá", icon: "euro" },
  { to: "/history", label: "Lịch sử", icon: "history" },
  { to: "/trash", label: "Thùng rác", icon: "trash-2" },
];

/** Tên trang (thanh breadcrumb) và mô tả ngắn dưới tên, theo đường dẫn. */
const PAGE_METAS = {
  "/dashboard": { breadcrumb: "Tổng quan", desc: "Tổng quan tình hình tài chính & kinh doanh" },
  "/incomes": { breadcrumb: "Khoản thu", desc: "Quản lý doanh thu từ đơn hàng & bán lẻ" },
  "/expenses": { breadcrumb: "Khoản chi", desc: "Theo dõi chi phí hoạt động & đối soát thuế" },
  "/ledger": { breadcrumb: "Thu & chi", desc: "Khoản thu và khoản chi cùng một bộ lọc, mở từ trang Báo cáo" },
  "/reports": { breadcrumb: "Báo cáo", desc: "Báo cáo tài chính & phân tích lợi nhuận" },
  "/etsy-stats": { breadcrumb: "Sản phẩm & Quảng cáo", desc: "Sản phẩm Etsy nhiều lượt xem & tiền quảng cáo theo tháng" },
  "/translations": { breadcrumb: "Bản dịch", desc: "Nhập bản dịch tiếng Đức cho giao diện web" },
  "/fx": { breadcrumb: "Tỷ giá", desc: "Tự nhập tỷ giá EUR → USD theo tháng, hoặc riêng từng ngày" },
  "/history": { breadcrumb: "Lịch sử", desc: "Nhật ký thêm, sửa, xóa khoản thu chi và loại" },
  "/trash": { breadcrumb: "Thùng rác", desc: "Khôi phục hoặc xóa vĩnh viễn các khoản đã xóa" },
};

/** Đường dẫn → đối tượng trang (mỗi trang có init / render / destroy). */
const ROUTES = {
  "/dashboard": DashboardPage,
  "/incomes": IncomesPage,
  "/expenses": ExpensesPage,
  "/ledger": LedgerPage,
  "/reports": ReportsPage,
  "/etsy-stats": EtsyStatsPage,
  "/translations": TranslationsPage,
  "/fx": FxPage,
  "/history": HistoryPage,
  "/trash": TrashPage,
};

/** Giao diện tối đang bật không (nhớ trong localStorage). */
let darkMode = localStorage.getItem("fm_theme") === "dark";
/** Hàm chạy khi bấm nút đồng ý của hộp xác nhận đang mở. */
let confirmHandler = null;
/** Trang đang hiện: đường dẫn, đối tượng trang, tham số trên địa chỉ. */
const current = { path: null, page: null, query: new URLSearchParams() };

/**
 * Vẽ khung app một lần: sidebar, topbar (nút menu trên điện thoại, ô chọn shop, nút ngôn ngữ, loại tiền, sáng / tối), hộp xác nhận, vùng toast; rồi gắn sự
 * kiện cho các nút đó và hộp xác nhận (bấm nền hoặc Hủy để đóng, bấm đồng ý thì đóng rồi chạy hàm đã giao).
 */
function renderShell() {
  document.getElementById("root").innerHTML = `
    <aside class="sidebar-new">
      <a href="#/dashboard" class="sb-brand" title="Mina Store — Quản lý tài chính">
        <div class="sb-brand-wrap">
          <div class="sb-brand-icon-img" style="width: 40px; height: 40px" aria-hidden="true">
            <img src="assets/mina-store-logo.jpg" alt="Mina Store Logo" width="40" height="40" class="brand-logo-img" loading="eager" />
          </div>
          <div class="sb-brand-text" translate="no">
            <span class="sb-brand-name">
              <span class="brand-name-mina">Mina</span>
              <span class="brand-name-store">Store</span>
            </span>
            <span class="sb-brand-sub">
              <span class="brand-sub-dot" aria-hidden="true"></span>
              <span>Quản lý tài chính</span>
            </span>
          </div>
        </div>
      </a>
      <nav class="nav-new">
        <div class="nav-group-new">
          ${NAV_ITEMS.map((n) => `
            <a href="#${n.to}" title="${n.label}" class="nav-btn-new" data-path="${n.to}">
              ${icon(n.icon, 18)}
              <span class="nav-label-new">${n.label}</span>
            </a>`).join("")}
        </div>
      </nav>
    </aside>

    <div class="workspace-new">
      <header class="workspace-topbar">
        <button type="button" class="nav-toggle" id="nav-toggle" aria-label="Mở menu" aria-expanded="false">${icon("menu", 20)}</button>
        <div class="topbar-left">
          <div class="topbar-breadcrumb-row">
            <div class="topbar-breadcrumb">
              <a href="#/dashboard" class="topbar-root" title="Về trang Tổng quan">
                ${icon("layout-dashboard", 14)}
                <span>Tổng quan</span>
              </a>
              <span id="crumb-tail"></span>
            </div>
          </div>
          <div class="topbar-subtitle" id="page-desc"></div>
        </div>
        <div class="topbar-right">
          <div class="workspace-tools">
            <div class="shop-picker" id="shop-picker"></div>
            <div class="ccy-toggle" id="lang-toggle" role="group" aria-label="Ngôn ngữ giao diện" translate="no"></div>
            <div class="ccy-toggle" id="ccy-toggle" role="group" aria-label="Tiền hiển thị"></div>
            <button type="button" class="workspace-tool-btn" id="theme-btn"></button>
          </div>
        </div>
      </header>
      <section class="page" id="page"></section>
    </div>
    <div class="nav-scrim" id="nav-scrim"></div>

    <div class="modal-back" id="confirm-modal">
      <div class="modal modal-confirm">
        <div class="modal-confirm-icon">${icon("triangle-alert")}</div>
        <h3 id="confirm-title">Xác nhận xóa</h3>
        <p id="confirm-text"></p>
        <p class="confirm-note" id="confirm-note" hidden></p>
        <div class="modal-actions">
          <button class="btn secondary" type="button" id="confirm-cancel">Hủy bỏ</button>
          <button class="btn danger" type="button" id="confirm-ok"></button>
        </div>
      </div>
    </div>

    <div class="toast-wrap"></div>`;

  document.getElementById("nav-toggle").addEventListener("click", () => setNavOpen(!document.body.classList.contains("nav-open")));
  document.getElementById("nav-scrim").addEventListener("click", () => setNavOpen(false));
  document.getElementById("ccy-toggle").addEventListener("click", (e) => {
    const btn = e.target.closest("[data-ccy]");
    if (btn && btn.dataset.ccy !== store.ccy) setCcy(btn.dataset.ccy);
  });
  document.getElementById("lang-toggle").addEventListener("click", (e) => {
    const btn = e.target.closest("[data-lang]");
    if (btn && btn.dataset.lang !== i18n.lang) setLang(btn.dataset.lang);
  });
  document.getElementById("theme-btn").addEventListener("click", () => {
    darkMode = !darkMode;
    applyTheme();
  });

  const modal = document.getElementById("confirm-modal");
  modal.addEventListener("click", (e) => { if (e.target === modal) closeConfirm(); });
  document.getElementById("confirm-cancel").addEventListener("click", closeConfirm);
  document.getElementById("confirm-ok").addEventListener("click", () => {
    const fn = confirmHandler;
    closeConfirm();
    fn?.();
  });
}

/**
 * Áp dụng giao diện sáng / tối theo darkMode, lưu lựa chọn và cập nhật biểu tượng / chú thích của nút.
 */
function applyTheme() {
  document.documentElement.dataset.theme = darkMode ? "dark" : "light";
  localStorage.setItem("fm_theme", darkMode ? "dark" : "light");
  const btn = document.getElementById("theme-btn");
  btn.innerHTML = icon(darkMode ? "sun" : "moon", 17);
  btn.title = darkMode ? "Giao diện sáng" : "Giao diện tối";
  btn.setAttribute("aria-label", darkMode ? "Chuyển sang giao diện sáng" : "Chuyển sang giao diện tối");
  btn.setAttribute("aria-pressed", String(darkMode));
}

/** Nút đổi ngôn ngữ giao diện VI ⇄ DE (bản dịch nhập ở trang Bản dịch). */
function renderLangToggle() {
  document.getElementById("lang-toggle").innerHTML = I18N_LANGS.map(([v, label, name]) => `
    <button type="button" class="ccy-opt${i18n.lang === v ? " on" : ""}" data-lang="${v}" aria-pressed="${i18n.lang === v}" title="${name}">${label}</button>`).join("");
}

/** Nút đổi tiền hiển thị USD ⇄ EUR trên thanh trên cùng (dùng chung cho mọi trang). */
function renderCcyToggle() {
  const rate = eurToUsdOn(localISO(new Date()));
  document.getElementById("ccy-toggle").innerHTML = [["USD", "$ USD"], ["EUR", "€ EUR"]].map(([v, label]) => `
    <button type="button" class="ccy-opt${store.ccy === v ? " on" : ""}" data-ccy="${v}" aria-pressed="${store.ccy === v}"
      title="Hiển thị số tiền bằng ${v} · tỷ giá tháng này 1 EUR = ${fmtRate(rate)} USD">${label}</button>`).join("");
}

/**
 * Hộp xác nhận. `opts`: { title, okLabel, note } — note là dòng lưu ý nhỏ bên dưới.
 * Mặc định nút là "Xóa"; chỉ dùng "Xóa vĩnh viễn" khi dữ liệu không khôi phục được.
 */
function openConfirm(text, onOk, opts = {}) {
  confirmHandler = onOk;
  document.getElementById("confirm-title").textContent = opts.title || "Xác nhận xóa";
  document.getElementById("confirm-text").textContent = text;
  const note = document.getElementById("confirm-note");
  note.hidden = !opts.note;
  note.innerHTML = opts.note ? `${icon("info", 14)}<span>${esc(opts.note)}</span>` : "";
  document.getElementById("confirm-ok").innerHTML = `${icon(opts.icon || "trash-2")} ${esc(opts.okLabel || "Xóa")}`;
  document.getElementById("confirm-modal").classList.add("open");
}
/** Lưu ý hiện trong hộp xác nhận xóa: khoản vào Thùng rác và khôi phục được trong 30 ngày. */
const TRASH_NOTE = "Khoản bị xóa sẽ được chuyển vào Thùng rác và có thể khôi phục trong 30 ngày.";

/** Đóng hộp xác nhận và bỏ hàm đang chờ. */
function closeConfirm() {
  confirmHandler = null;
  document.getElementById("confirm-modal").classList.remove("open");
}

/** Chuyển trang, ví dụ navigate("/incomes?new=1"). `replace` = không thêm vào lịch sử. */
function navigate(to, replace = false) {
  if (replace) {
    history.replaceState(null, "", `#${to}`);
    route();
  } else {
    location.hash = to;
  }
}

/**
 * Mở / đóng thanh bên dạng trượt trên điện thoại (màn hình ≤ 640px, CSS ẩn thanh bên và hiện nút menu):
 * gắn lớp nav-open vào body để CSS trượt thanh bên ra và hiện lớp phủ; bấm lớp phủ hoặc chuyển trang thì đóng.
 */
function setNavOpen(open) {
  document.body.classList.toggle("nav-open", open);
  document.getElementById("nav-toggle").setAttribute("aria-expanded", String(open));
}

/** Tách địa chỉ sau dấu # thành đường dẫn (mặc định /dashboard) và tham số. */
function parseHash() {
  const raw = location.hash.slice(1) || "/dashboard";
  const [path, qs = ""] = raw.split("?");
  return { path, query: new URLSearchParams(qs) };
}

/** Đánh dấu mục menu đang mở, cập nhật breadcrumb và mô tả trang. */
function updateShell(path) {
  const meta = PAGE_METAS[path];
  document.querySelectorAll(".nav-btn-new").forEach((a) => a.classList.toggle("active", a.dataset.path === path));
  document.getElementById("crumb-tail").innerHTML = path !== "/dashboard"
    ? `<span class="topbar-sep">/</span><span class="topbar-cur">${meta.breadcrumb}</span>`
    : "";
  document.getElementById("page-desc").textContent = meta.desc;
  setNavOpen(false);
}

/**
 * Hiện trang theo địa chỉ hiện tại: đường dẫn lạ thì về Tổng quan; đổi trang thì hủy trang cũ, khởi tạo trang mới,
 * cập nhật khung và cuộn về đầu; rồi vẽ trang với tham số mới.
 */
function route() {
  const { path, query } = parseHash();
  const page = ROUTES[path];
  if (!page) {
    navigate("/dashboard", true);
    return;
  }
  const changed = path !== current.path;
  if (changed) {
    current.page?.destroy();
    current.path = path;
    current.page = page;
    page.init();
    updateShell(path);
  }
  current.query = query;
  renderPage();
  if (changed) {
    window.scrollTo({ top: 0, left: 0, behavior: "auto" });
    document.querySelectorAll(".table-wrap").forEach((el) => { el.scrollLeft = 0; });
  }
}

/** Vẽ lại trang đang mở (gọi mỗi khi dữ liệu / loại tiền / ngôn ngữ đổi). */
function renderPage() {
  if (current.page) current.page.render(document.getElementById("page"), current.query);
}

// ---- Ô ngày gõ số dd/mm/yyyy (dateFieldHtml trong format.js), dùng chung cho mọi trang
/** Ô gõ ngày: định dạng dd/mm/yyyy ngay khi gõ (xóa thì để nguyên). */
document.addEventListener("input", (e) => {
  const t = e.target;
  if (!t.classList?.contains("date-text") || e.inputType?.startsWith("delete")) return;
  t.value = maskDateText(t.value);
});
/** Bấm vào ô ngày: chọn sẵn cả ngày cũ để gõ là thay luôn. */
document.addEventListener("focusin", (e) => {
  const t = e.target;
  if (t.classList?.contains("date-text")) setTimeout(() => { if (document.activeElement === t) t.select(); });
});

/**
 * Định dạng khi đang gõ ngày: gõ đủ ngày thì tự nhảy sang tháng, đủ tháng thì nhảy sang năm (dd/mm/yyyy).
 * Chữ số đầu không thể là hàng chục (ngày 4–9, tháng 2–9) hoặc gõ "/" sau 1 chữ số → tự thêm số 0 và nhảy luôn.
 */
function maskDateText(raw) {
  const seg = ["", "", ""];
  const max = [2, 2, 4];
  let i = 0;
  for (const ch of String(raw)) {
    if (/\d/.test(ch)) {
      if (i < 2 && seg[i].length === max[i]) i++;
      if (seg[i].length >= max[i]) continue;
      seg[i] += ch;
      if (i < 2 && seg[i].length === 1 && Number(ch) > (i === 0 ? 3 : 1)) { seg[i] = "0" + ch; i++; }
    } else if (/[/.\-\s]/.test(ch) && i < 2 && seg[i]) {
      if (seg[i].length === 1) seg[i] = "0" + seg[i];
      i++;
    }
  }
  let out = seg[0];
  if (seg[0].length === 2 && (i >= 1 || seg[1])) out += "/" + seg[1];
  else if (seg[0].length === 2) out += "/";
  if (seg[1].length === 2) out += "/" + seg[2];
  return out;
}
/** Ô ngày: Enter để áp dụng, Esc để trả về ngày đang có. */
document.addEventListener("keydown", (e) => {
  const t = e.target;
  if (!t.classList?.contains("date-text")) return;
  if (e.key === "Enter") { e.preventDefault(); commitDateText(t); }
  else if (e.key === "Escape") t.value = dmy(t.parentElement.querySelector(".date-native").value);
});
/** Rời ô ngày thì áp dụng ngày vừa gõ. */
document.addEventListener("focusout", (e) => {
  if (e.target.classList?.contains("date-text")) commitDateText(e.target, e.relatedTarget);
});
/** Khung cách tính đang mở của nút "?" ở ô chỉ số (null = không mở). */
let kpiHelpPop = null;
/** Đóng khung cách tính đang mở. */
function closeKpiHelp() {
  kpiHelpPop?.remove();
  kpiHelpPop = null;
}
/**
 * Bấm nút "?" của ô chỉ số: mở khung cách tính ngay dưới nút (bấm lại thì đóng). Chạy ở pha capture và chặn lan ra
 * ô vì ô ở trang Báo cáo là link mở tab mới. Bấm ra ngoài khung thì đóng.
 */
document.addEventListener("click", (e) => {
  const btn = e.target.closest?.(".kpi-help");
  if (!btn) {
    if (kpiHelpPop && !kpiHelpPop.contains(e.target)) closeKpiHelp();
    return;
  }
  e.preventDefault();
  e.stopPropagation();
  const same = kpiHelpPop?.dataset.for === btn.dataset.help;
  closeKpiHelp();
  if (same) return;
  const pop = document.createElement("div");
  pop.className = "kpi-help-pop";
  pop.dataset.for = btn.dataset.help;
  pop.setAttribute("role", "dialog");
  pop.innerHTML = `<div class="kpi-help-title">${esc(btn.dataset.helpTitle)}</div>${btn.dataset.help.split("\n").map((l) => `<p>${esc(l)}</p>`).join("")}`;
  document.body.appendChild(pop);
  const r = btn.getBoundingClientRect();
  const w = pop.offsetWidth;
  pop.style.left = `${Math.max(8, Math.min(r.right - w, window.innerWidth - w - 8))}px`;
  pop.style.top = `${r.bottom + 6}px`;
  kpiHelpPop = pop;
}, true);
/** Esc, cuộn trang, đổi cỡ cửa sổ hoặc chuyển trang thì đóng khung cách tính. */
document.addEventListener("keydown", (e) => { if (e.key === "Escape") closeKpiHelp(); });
window.addEventListener("scroll", closeKpiHelp, true);
window.addEventListener("resize", closeKpiHelp);
window.addEventListener("hashchange", closeKpiHelp);
/** Bấm nút lịch cạnh ô ngày thì mở lịch của ô ngày ẩn. */
document.addEventListener("click", (e) => {
  const btn = e.target.closest?.(".date-pick-btn");
  if (!btn) return;
  const native = btn.parentElement.querySelector(".date-native");
  try { native.showPicker(); } catch { native.focus(); }
});
/** Chọn trên lịch → hiện lại ngày dạng dd/mm/yyyy trong ô gõ. */
document.addEventListener("change", (e) => {
  const t = e.target;
  if (t.classList?.contains("date-native")) t.parentElement.querySelector(".date-text").value = dmy(t.value);
}, true);

/** Áp dụng ngày vừa gõ: báo "change" trên ô ngày ẩn để trang lọc lại; giữ con trỏ ở ô ngày kế tiếp nếu đang Tab sang. */
function commitDateText(text, next) {
  const native = text.parentElement?.querySelector(".date-native");
  if (!native) return;
  const iso = parseDmy(text.value);
  if (iso === null) {
    toast("Ngày không hợp lệ. Nhập dạng dd/mm/yyyy, ví dụ 29/09/2026.");
    text.value = dmy(native.value);
    return;
  }
  text.value = dmy(iso);
  if (iso === native.value) return;
  native.value = iso;
  const nextKey = next?.classList?.contains("date-text") ? next.dataset.dateKey : "";
  native.dispatchEvent(new Event("change", { bubbles: true }));
  if (nextKey) {
    const el = document.querySelector(`.date-text[data-date-key="${nextKey}"]`);
    if (el && el !== document.activeElement) { el.focus(); el.select(); }
  }
}

// ---- Đồng bộ Etsy tự động: mỗi phút hỏi backend; có lần chạy mới nhập thêm đơn thì tải lại dữ liệu.
/**
 * Hỏi trạng thái đồng bộ Etsy tự động (mỗi phút). Backend vừa ghi / cập nhật tiền quảng cáo (mỗi giờ) hoặc vừa nhập
 * thêm đơn mới thì báo và tải lại dữ liệu; chỉ đổi trạng thái bật / tắt thì vẽ lại trang.
 */
async function pollEtsyAuto() {
  let a;
  try { a = await etsyAutoSync(); } catch { return; }
  const changed = store.etsyAuto?.enabled !== a.enabled;
  store.etsyAuto = a;
  if (store.etsyAdsSeen !== undefined && a.adsLastRunAt !== store.etsyAdsSeen && a.lastAdsImported > 0) {
    toast(`Đã cập nhật tiền quảng cáo Etsy vào Khoản chi (${a.lastAdsImported} tháng)`);
    reload();
  }
  store.etsyAdsSeen = a.adsLastRunAt;
  if (store.etsyAutoSeen !== undefined && a.lastRunAt !== store.etsyAutoSeen && a.lastImported > 0) {
    toast(`Đã tự động nhập ${a.lastImported} đơn Etsy mới`);
    store.etsyAutoSeen = a.lastRunAt;
    reload();
    return;
  }
  store.etsyAutoSeen = a.lastRunAt;
  if (changed) emitStore();
}

/**
 * Nút "Lên đầu trang" ở góc dưới phải, chỉ hiện khi đã cuộn xuống quá 400 px. Gắn ngoài #root để không mất khi khung
 * trang vẽ lại.
 */
function initBackToTop() {
  const btn = document.createElement("button");
  btn.type = "button";
  btn.className = "back-to-top";
  btn.title = "Lên đầu trang";
  btn.setAttribute("aria-label", "Lên đầu trang");
  btn.innerHTML = icon("chevron-up", 20);
  btn.addEventListener("click", () => {
    const smooth = !window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    window.scrollTo({ top: 0, behavior: smooth ? "smooth" : "auto" });
  });
  document.body.appendChild(btn);
  const update = () => btn.classList.toggle("is-visible", window.scrollY > 400);
  window.addEventListener("scroll", update, { passive: true });
  update();
}

// ---- Khởi động
renderShell();
initShops();
applyTheme();
renderCcyToggle();
renderLangToggle();
i18nStart();
i18nEditInit();
initColumnResize();
initBackToTop();
onStoreChange(renderPage);
onStoreChange(renderCcyToggle);
onStoreChange(renderLangToggle);
window.addEventListener("hashchange", route);
route();
reload();
loadFx();
pollEtsyAuto();
setInterval(pollEtsyAuto, 60 * 1000);
