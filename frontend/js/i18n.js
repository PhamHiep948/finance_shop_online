// Dịch giao diện tiếng Việt → tiếng Đức theo từ điển admin nhập ở trang Bản dịch (#/translations, lưu database).
// Các trang vẫn viết chữ tiếng Việt như cũ; ở chế độ "de", mọi chữ hiện trên màn hình (chữ trong thẻ, placeholder,
// title, aria-label, nhãn biểu đồ) được thay bằng bản dịch nếu có, chưa dịch thì giữ tiếng Việt.
// Chữ chưa có trong từ điển được tự gửi lên backend (/translations/discover) để admin thấy và dịch.
// Số trong chữ được thay bằng {0}, {1}… nên "Trang 2 / 5" và "Trang 3 / 9" dùng chung một bản dịch "Seite {0} / {1}".
// Vùng có thuộc tính translate="no" (dữ liệu người dùng: tên sản phẩm, nội dung khoản chi…) không dịch và không gom.
// Mỗi chữ gom kèm trang đang hiện nó (/reports, /incomes…) để trang Bản dịch mở đúng trang và khoanh chữ đó cho xem.

/** Các ngôn ngữ giao diện: mã, nhãn ngắn, tên đầy đủ. */
const I18N_LANGS = [["vi", "VI", "Tiếng Việt"], ["de", "DE", "Deutsch"]];
/** Các thuộc tính chứa chữ cần dịch. */
const I18N_ATTRS = ["placeholder", "title", "aria-label"];
/**
 * Vùng không dịch: script, ô nhập dài, mã (.cell-code: mã đơn, mã hóa đơn… là dữ liệu, không phải chữ giao diện), translate="no".
 */
const I18N_SKIP = 'script, style, textarea, code, .cell-code, [contenteditable="true"], [translate="no"]';
/** Số chữ tối đa gửi lên backend mỗi lần. */
const I18N_DISCOVER_BATCH = 300;

/**
 * Trạng thái dịch: lang = ngôn ngữ đang chọn (địa chỉ có ?lang=de / ?lang=vi thì theo địa chỉ, chỉ cho tab đó, không
 * nhớ lại); dict = chữ gốc (đã chuẩn hóa) → tiếng Đức; known = chữ gốc backend đã có (kể cả chưa dịch / bỏ qua) nên
 * không gửi lại; pages = chữ gốc → các trang backend đã ghi nhận có chữ đó; queue = trang → các chữ chờ gửi ("" = chữ
 * của khung chung, không thuộc trang nào); timer = hẹn giờ gửi; texts = text node → { chữ gốc, chữ đã hiện }; attrs =
 * phần tử → { thuộc tính: { chữ gốc, chữ đã hiện } }; observer = bộ theo dõi DOM.
 */
const i18n = {
  lang: (() => {
    try {
      const forced = typeof location === "undefined" ? null : new URLSearchParams(location.search).get("lang");
      if (forced === "de" || forced === "vi") return forced;
      return localStorage.getItem("fm_lang") === "de" ? "de" : "vi";
    } catch { return "vi"; }
  })(),
  dict: new Map(),
  known: new Set(),
  pages: new Map(),
  loaded: false,
  queue: new Map(),
  timer: 0,
  texts: new WeakMap(),
  attrs: new WeakMap(),
  observer: null,
};

/** Bỏ khoảng trắng thừa ở hai đầu và giữa chữ. */
const i18nNormalize = (s) => String(s ?? "").replace(/\s+/g, " ").trim();

/** Chữ có ít nhất 2 chữ cái mới cần dịch (bỏ qua số tiền, ngày, ký hiệu…). */
const i18nWorthy = (s) => /\p{L}[^]*\p{L}/u.test(s);

/**
 * Tên loại / phạm vi có sẵn của hệ thống (FinanceSeeder, tiền xưởng / ship tự tạo): vẫn dịch như chữ giao diện.
 */
const I18N_BUILTIN_NAMES = new Set([
  "Bán hàng", "Thu khác", "Nguyên vật liệu", "Bao bì / đóng gói", "Vận chuyển", "Quảng cáo", "Phí dịch vụ",
  "Lương nhân viên", "Điện / nước / Internet", "Thuê mặt bằng", "Công cụ / thiết bị", "Chi khác",
  "Tiền xưởng", "Phí ship", "Nội địa", "Quốc tế",
]);

/**
 * Tên người dùng tự thêm (nhóm sản phẩm, loại chi, phạm vi, nhóm báo cáo, trạng thái đơn, shop): tạm thời không dịch, không gom.
 * Tên hiện ở rất nhiều chỗ (bảng, ô chọn, biểu đồ…) nên so theo danh sách thay vì đánh dấu từng chỗ.
 */
function i18nIsUserName(norm) {
  i18n.userNames = i18n.userNames || new Set([INCOME_CATEGORIES, EXPENSE_CATEGORIES, SCOPES, CATEGORY_GROUPS, ORDER_STATUSES, SHOPS]
    .flatMap((list) => list.map((c) => i18nNormalize(c.name)))
    .filter((name) => !I18N_BUILTIN_NAMES.has(name)));
  return i18n.userNames.has(norm);
}
/** Dữ liệu tải lại (reload) hoặc sửa tên thì bỏ danh sách tên người dùng, dựng lại ở lần tra kế tiếp. */
onStoreChange(() => { i18n.userNames = null; });

/** "Trang 2 / 5" → { key: "Trang {0} / {1}", nums: ["2", "5"] }. */
function i18nTemplate(text) {
  const nums = [];
  const key = text.replace(/\d+(?:[.,]\d+)*/g, (n) => `{${nums.push(n) - 1}}`);
  return { key, nums };
}

/** Thay {0}, {1}… trong `text` bằng `args`; thiếu thì giữ nguyên chỗ đó. */
function i18nFill(text, args) {
  return text.replace(/\{(\d+)\}/g, (all, i) => (args[i] === undefined ? all : String(args[i])));
}

/**
 * Khóa (dạng có {0}, {1}…) của chữ `text` nếu là chữ giao diện cần dịch (có ít nhất 2 chữ cái, không phải tên người
 * dùng tự đặt); không thì null.
 */
function i18nKeyOf(text) {
  const norm = i18nNormalize(text);
  if (!norm || !i18nWorthy(norm) || i18nIsUserName(norm)) return null;
  return i18nTemplate(norm).key;
}

/**
 * Bản dịch của chữ tiếng Việt `text` sang ngôn ngữ đang chọn; null nếu không cần / chưa có bản dịch.
 * `discover` = gửi chữ chưa có trong từ điển (hoặc chưa ghi nhận ở trang `page`) lên backend.
 */
function i18nLookup(text, { lang = i18n.lang, discover = true, page = "" } = {}) {
  const norm = i18nNormalize(text);
  if (!norm || !i18nWorthy(norm) || i18nIsUserName(norm)) return null;
  const { key, nums } = i18nTemplate(norm);
  if (discover) i18nDiscover(key, page);
  if (lang !== "de") return null;
  const exact = i18n.dict.get(norm);
  if (exact) return exact;
  const de = i18n.dict.get(key);
  return de ? i18nFill(de, nums) : null;
}

/** Chữ `key` có cần gửi backend cho trang `page` không: chữ chưa có, hoặc có rồi nhưng chưa ghi nhận ở trang này. */
const i18nNeedsSend = (key, page) => !i18n.known.has(key) || Boolean(page && !i18n.pages.get(key)?.has(page));

/** Đưa chữ cần gửi vào hàng chờ theo trang; gom trong 2 giây rồi gửi một lần (chữ quá dài thì bỏ). */
function i18nDiscover(key, page = "") {
  if (key.length > 1000 || !i18nNeedsSend(key, page) || i18n.queue.get(page)?.has(key)) return;
  if (!i18n.queue.has(page)) i18n.queue.set(page, new Set());
  i18n.queue.get(page).add(key);
  clearTimeout(i18n.timer);
  i18n.timer = setTimeout(i18nFlush, 2000);
}

/** Ghi (hoặc bỏ khi gửi lỗi) trang `page` vào danh sách trang của chữ `key` ở phía trình duyệt. */
function i18nMarkPage(key, page, on) {
  if (!page) return;
  if (!i18n.pages.has(key)) i18n.pages.set(key, new Set());
  i18n.pages.get(key)[on ? "add" : "delete"](page);
}

/**
 * Gửi các chữ đang chờ lên backend, mỗi trang một lần (tối đa 300 chữ mỗi trang). Chỉ gửi sau khi đã tải xong từ điển,
 * để không gửi lại chữ backend đã có; đánh dấu đã có / đã ghi trang trước khi gửi, gửi lỗi thì bỏ đánh dấu để lần sau
 * gửi lại.
 */
async function i18nFlush() {
  if (!i18n.loaded) return;
  const groups = [...i18n.queue].map(([page, keys]) => [page, [...keys].filter((x) => i18nNeedsSend(x, page)).slice(0, I18N_DISCOVER_BATCH)]);
  i18n.queue.clear();
  await Promise.all(groups.filter(([, sources]) => sources.length).map(async ([page, sources]) => {
    const fresh = sources.filter((x) => !i18n.known.has(x));
    fresh.forEach((x) => i18n.known.add(x));
    sources.forEach((x) => i18nMarkPage(x, page, true));
    try {
      await api("/translations/discover", { method: "POST", body: page ? { sources, page } : { sources } });
    } catch (e) {
      fresh.forEach((x) => i18n.known.delete(x));
      sources.forEach((x) => i18nMarkPage(x, page, false));
      console.warn("Không gửi được chữ cần dịch:", e.message);
    }
  }));
}

/** Nạp từ điển từ backend; `rows` = [{ source, de, ignored, pages }]. */
function i18nSetDictionary(rows) {
  i18n.dict = new Map(rows.filter((x) => x.de && !x.ignored).map((x) => [i18nNormalize(x.source), x.de]));
  i18n.known = new Set(rows.map((x) => i18nNormalize(x.source)));
  i18n.pages = new Map(rows.map((x) => [i18nNormalize(x.source), new Set(x.pages || [])]));
  i18n.loaded = true;
}

/** Tải từ điển từ backend (lỗi thì vẫn chạy, giữ tiếng Việt), dịch cả trang và gửi các chữ mới đã gom. */
async function i18nLoad() {
  try {
    i18nSetDictionary(await api("/translations"));
  } catch (e) {
    console.warn("Không tải được bản dịch giao diện:", e.message);
    i18n.loaded = true;
  }
  i18nApply(document.body);
  i18nFlush();
}

// ---------------------------------------------------------------- Dịch trên trang

/** Đường dẫn trang đang mở theo địa chỉ sau dấu # (bỏ tham số), mặc định /dashboard. */
const i18nCurrentPage = () => (location.hash.slice(1) || "/dashboard").split("?")[0];

/**
 * Trang của chữ nằm trong phần tử `el`: chữ trong vùng nội dung trang (#page, kể cả cửa sổ của trang) thuộc trang
 * đang mở; chữ ở khung chung (menu, thanh trên, toast) không thuộc trang nào ("").
 */
const i18nPageOf = (el) => (el?.closest?.("#page") ? i18nCurrentPage() : "");

/**
 * Dịch một text node; nhớ chữ gốc để đổi ngôn ngữ qua lại không bị dịch chồng: app vừa ghi chữ mới vào node thì đó
 * là chữ gốc, còn đúng chữ mình đã dịch thì giữ chữ gốc cũ. Phần tử chứa chữ giao diện được gắn class i18n-editable
 * để chế độ sửa bản dịch (i18n-edit.js) viền đứt quanh nó.
 */
function i18nText(node) {
  const cur = node.nodeValue;
  const rec = i18n.texts.get(node);
  const src = rec && cur === rec.out ? rec.src : cur;
  const de = i18nLookup(src, { page: i18nPageOf(node.parentElement) });
  const out = de == null ? src : src.match(/^\s*/)[0] + de + src.match(/\s*$/)[0];
  if (out !== cur) node.nodeValue = out;
  i18n.texts.set(node, { src, out });
  if (node.parentElement && i18nKeyOf(src)) node.parentElement.classList.add("i18n-editable");
}

/** Dịch một thuộc tính (placeholder, title, aria-label) của phần tử, nhớ chữ gốc giống i18nText. */
function i18nAttr(el, name) {
  const cur = el.getAttribute(name);
  if (cur == null) return;
  const recs = i18n.attrs.get(el) || {};
  const rec = recs[name];
  const src = rec && cur === rec.out ? rec.src : cur;
  const out = i18nLookup(src, { page: i18nPageOf(el) }) ?? src;
  if (out !== cur) el.setAttribute(name, out);
  recs[name] = { src, out };
  i18n.attrs.set(el, recs);
}

/** Phần tử có nằm trong vùng không dịch không. */
const i18nSkipped = (el) => Boolean(el?.closest?.(I18N_SKIP));

/** Dịch mọi chữ trong `root` (kể cả chính nó). */
function i18nApply(root) {
  if (!root) return;
  if (root.nodeType === Node.TEXT_NODE) {
    if (!i18nSkipped(root.parentElement)) i18nText(root);
    return;
  }
  if (root.nodeType !== Node.ELEMENT_NODE || i18nSkipped(root)) return;
  const walker = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT, {
    acceptNode: (n) => (n.nodeType === Node.ELEMENT_NODE && n.matches(I18N_SKIP) ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_ACCEPT),
  });
  for (let n = root; n; n = walker.nextNode()) {
    if (n.nodeType === Node.TEXT_NODE) i18nText(n);
    else I18N_ATTRS.forEach((a) => n.hasAttribute(a) && i18nAttr(n, a));
  }
}

/** Dịch tiêu đề tab trình duyệt (nhớ tiêu đề gốc). */
function i18nTitle() {
  const src = i18n.titleSrc ?? (i18n.titleSrc = document.title);
  document.title = i18nLookup(src) ?? src;
}

// ---------------------------------------------------------------- Khoanh chữ cho admin xem

/** Thời gian chờ tối đa để chữ cần khoanh hiện ra (trang còn đang tải dữ liệu), và thời gian giữ khoanh khi trang vẽ lại. */
const I18N_SPOT_WAIT = 10000;
const I18N_SPOT_KEEP = 30000;

/**
 * Phần tử đang hiện chữ gốc `key` (dạng có {0}, {1}…) trong vùng nội dung trang: so theo chữ gốc tiếng Việt đã nhớ
 * khi dịch (nên tìm được cả khi trang đang hiện tiếng Đức), xét cả chữ trong thẻ lẫn placeholder / title / aria-label.
 * Chỉ lấy phần tử đang hiện trên màn hình (bỏ phần đang ẩn như cửa sổ chưa mở); không thấy thì null.
 */
function i18nFindSpot(key) {
  const root = document.getElementById("page");
  if (!root) return null;
  const same = (src) => {
    const norm = i18nNormalize(src);
    return Boolean(norm) && i18nTemplate(norm).key === key;
  };
  const visible = (el) => el && el.getClientRects().length > 0;
  const walker = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT);
  for (let n = walker.nextNode(); n; n = walker.nextNode()) {
    if (n.nodeType === Node.TEXT_NODE) {
      const rec = i18n.texts.get(n);
      if (same(rec && n.nodeValue === rec.out ? rec.src : n.nodeValue) && visible(n.parentElement)) return n.parentElement;
    } else {
      const recs = i18n.attrs.get(n) || {};
      const hit = I18N_ATTRS.some((a) => {
        const cur = n.getAttribute(a);
        return cur != null && same(recs[a] && cur === recs[a].out ? recs[a].src : cur);
      });
      if (hit && visible(n)) return n;
    }
  }
  return null;
}

/**
 * Mở từ nút "Xem trên trang" của trang Bản dịch (địa chỉ có ?tr=<chữ gốc>): chờ từ điển và trang tải xong rồi khoanh
 * viền nhấp nháy quanh chữ đó và cuộn tới. Trang vẽ lại (tải xong dữ liệu, đổi bộ lọc…) làm mất khoanh thì tìm và
 * khoanh lại trong 30 giây đầu. Sau 10 giây vẫn không thấy thì báo: chữ có thể nằm trong cửa sổ, menu hoặc biểu đồ
 * (phải bấm mở mới hiện, biểu đồ vẽ trên canvas nên không khoanh được).
 */
function i18nSpot(key) {
  const started = Date.now();
  let shown = null;
  let found = false;
  const timer = setInterval(() => {
    const waited = Date.now() - started;
    if (waited > I18N_SPOT_KEEP) { clearInterval(timer); return; }
    if (shown?.isConnected || !i18n.loaded) return;
    shown = i18nFindSpot(key);
    if (shown) {
      shown.classList.add("i18n-spot");
      if (!found) {
        shown.scrollIntoView({ block: "center", behavior: "smooth" });
        toast("Chữ cần xem được khoanh viền vàng trên trang.");
      }
      found = true;
    } else if (!found && waited > I18N_SPOT_WAIT) {
      clearInterval(timer);
      toast("Không thấy chữ này trên màn hình: có thể nó nằm trong cửa sổ / menu phải bấm mở, hoặc trong biểu đồ.");
    }
  }, 400);
}

/** Theo dõi mọi thay đổi trên trang (vẽ lại trang, toast, modal…) để dịch ngay; địa chỉ có ?tr=… thì khoanh chữ đó. */
function i18nStart() {
  i18n.observer = new MutationObserver((muts) => {
    muts.forEach((m) => {
      if (m.type === "childList") m.addedNodes.forEach(i18nApply);
      else if (m.type === "characterData") i18nApply(m.target);
      else if (!i18nSkipped(m.target)) i18nAttr(m.target, m.attributeName);
    });
  });
  i18n.observer.observe(document.body, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: I18N_ATTRS });
  document.documentElement.lang = i18n.lang;
  i18nTitle();
  i18nLoad();
  const spot = new URLSearchParams(location.search).get("tr");
  if (spot) i18nSpot(spot);
}

/** Đổi ngôn ngữ giao diện. Trang được vẽ lại để biểu đồ cũng đổi chữ. */
function setLang(lang) {
  i18n.lang = lang === "de" ? "de" : "vi";
  try { localStorage.setItem("fm_lang", i18n.lang); } catch { /* bỏ qua */ }
  document.documentElement.lang = i18n.lang;
  i18nTitle();
  i18nApply(document.body);
  emitStore();
}

/**
 * Plugin Chart.js dịch nhãn biểu đồ (vẽ trên canvas, không phải chữ trên trang). Biểu đồ đặt `plugins.i18n: false`
 * thì bỏ qua (ảnh trong PDF).
 */
if (typeof Chart !== "undefined") {
  Chart.register({
    id: "i18n",
    /**
     * Trước mỗi lần vẽ biểu đồ: dịch nhãn trục và tên các dãy số. Trang thay mảng nhãn mới (hoặc lần đầu) thì đó là
     * nhãn gốc; còn là mảng mình đã dịch thì dùng nhãn gốc cũ.
     */
    beforeUpdate(chart, args, opts) {
      if (opts === false || chart.options?.plugins?.i18n === false) return;
      const d = chart.data;
      const src = chart.$i18n && d.labels === chart.$i18n.out && d.datasets.length === chart.$i18n.ds.length
        ? chart.$i18n
        : { labels: d.labels ? [...d.labels] : null, ds: d.datasets.map((x) => x.label) };
      const page = i18nPageOf(chart.canvas);
      const t = (v) => (typeof v === "string" ? i18nLookup(v, { page }) ?? v : v);
      if (src.labels) d.labels = src.labels.map(t);
      d.datasets.forEach((x, i) => { x.label = t(src.ds[i]); });
      chart.$i18n = { ...src, out: d.labels };
    },
  });
}
