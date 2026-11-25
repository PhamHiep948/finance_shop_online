// Chế độ sửa bản dịch ngay trên trang: bấm nút "Sửa bản dịch" (thanh trên, cạnh nút đổi ngôn ngữ; nằm trên cả cửa sổ đang mở),
// các chữ giao diện dịch được có viền đứt; nhấn đúp vào chữ để mở ô sửa tiếng Đức, lưu thẳng vào từ điển (như trang
// Bản dịch) và đổi chữ trên trang ngay. Trong chế độ này bấm chuột vào trang không chạy chức năng (tránh nhấn đúp làm
// bấm nút hai lần); bấm lại nút để tắt và dùng trang bình thường.

/** Trạng thái chế độ sửa: on = đang bật; box = ô sửa đang mở; target = phần tử chứa chữ đang sửa. */
const i18nEdit = { on: false, box: null, target: null };

/** Phần tử thuộc giao diện của chế độ sửa (nút bật / tắt, ô sửa): bấm vào vẫn chạy bình thường. */
const i18nEditOwn = (el) => Boolean(el?.closest?.(".i18n-edit-toggle, .i18n-editor"));

/**
 * Chữ giao diện (chữ gốc tiếng Việt và khóa dạng có {0}, {1}…) của text node `node`: lấy chữ gốc đã nhớ khi dịch nên
 * vẫn đúng khi trang đang hiện tiếng Đức. Node trong vùng không dịch hoặc không phải chữ giao diện thì null.
 */
function i18nEditFromText(node) {
  if (node?.nodeType !== Node.TEXT_NODE || i18nSkipped(node.parentElement)) return null;
  const rec = i18n.texts.get(node);
  const key = i18nKeyOf(rec && node.nodeValue === rec.out ? rec.src : node.nodeValue);
  return key ? { key, el: node.parentElement } : null;
}

/** Chữ giao diện trong thuộc tính placeholder / title / aria-label của phần tử `el` (lấy chữ gốc đã nhớ); không có thì null. */
function i18nEditFromAttrs(el) {
  const recs = i18n.attrs.get(el) || {};
  for (const name of I18N_ATTRS) {
    const cur = el.getAttribute(name);
    if (cur == null) continue;
    const key = i18nKeyOf(recs[name] && cur === recs[name].out ? recs[name].src : cur);
    if (key) return { key, el };
  }
  return null;
}

/**
 * Chữ giao diện ở chỗ nhấn đúp: ưu tiên đúng text node dưới con trỏ chuột; không trúng chữ (bấm vào biểu tượng, khoảng
 * trống, ô nhập) thì đi lên tối đa 3 tầng phần tử cha, ở mỗi tầng xét thuộc tính rồi đến chữ đầu tiên bên trong.
 * Gặp vùng không dịch (dữ liệu người dùng) thì dừng. Không thấy thì null.
 */
function i18nEditHit(e) {
  const pos = document.caretPositionFromPoint?.(e.clientX, e.clientY);
  const node = pos ? pos.offsetNode : document.caretRangeFromPoint?.(e.clientX, e.clientY)?.startContainer;
  const direct = i18nEditFromText(node);
  if (direct) return direct;
  let el = e.target;
  for (let level = 0; el && el !== document.body && level < 4; level++, el = el.parentElement) {
    if (i18nSkipped(el)) return null;
    const attr = i18nEditFromAttrs(el);
    if (attr) return attr;
    const walker = document.createTreeWalker(el, NodeFilter.SHOW_TEXT);
    for (let n = walker.nextNode(); n; n = walker.nextNode()) {
      const hit = i18nEditFromText(n);
      if (hit) return hit;
    }
  }
  return null;
}

/** Vẽ nút bật / tắt theo trạng thái. */
function i18nEditRenderToggle() {
  const btn = document.querySelector(".i18n-edit-toggle");
  if (!btn) return;
  btn.classList.toggle("on", i18nEdit.on);
  btn.innerHTML = i18nEdit.on ? `${icon("check", 15)} <span>Xong sửa</span>` : `${icon("languages", 15)} <span>Sửa bản dịch</span>`;
  btn.title = i18nEdit.on ? "Tắt chế độ sửa để dùng trang bình thường" : "Bật chế độ sửa: nhấn đúp vào chữ trên trang để sửa bản dịch tiếng Đức";
}

/** Bật / tắt chế độ sửa; bật lúc giao diện đang tiếng Việt thì nhắc chuyển DE để thấy bản dịch. */
function i18nEditSet(on) {
  i18nEdit.on = on;
  document.body.classList.toggle("i18n-editing", on);
  if (!on) i18nEditClose();
  i18nEditRenderToggle();
  if (on) {
    toast(i18n.lang === "de"
      ? "Nhấn đúp vào chữ cần sửa bản dịch."
      : "Nhấn đúp vào chữ cần sửa bản dịch. Chuyển giao diện sang DE để thấy bản dịch ngay trên trang.");
  }
}

/** Đóng ô sửa đang mở (nếu có) và bỏ đánh dấu chữ đang sửa. */
function i18nEditClose() {
  i18nEdit.box?.remove();
  i18nEdit.target?.classList.remove("i18n-edit-target");
  i18nEdit.box = null;
  i18nEdit.target = null;
}

/**
 * Đặt ô sửa cạnh phần tử `el`: dưới phần tử, thiếu chỗ thì lên trên; luôn nằm gọn trong màn hình.
 */
function i18nEditPlace(box, el) {
  const r = el.getBoundingClientRect();
  const w = box.offsetWidth;
  const h = box.offsetHeight;
  const left = Math.min(Math.max(8, r.left), window.innerWidth - w - 8);
  const below = r.bottom + 8;
  const top = below + h <= window.innerHeight - 8 ? below : Math.max(8, r.top - h - 8);
  box.style.left = `${left}px`;
  box.style.top = `${top}px`;
}

/**
 * Mở ô sửa cho chữ `key` (đang hiện ở phần tử `el`): chữ gốc tiếng Việt (chỗ điền số tô màu [1], [2]… như trang Bản
 * dịch), ô gõ tiếng Đức có sẵn bản dịch hiện tại. Ctrl + Enter để lưu, Esc để đóng.
 */
function i18nEditOpen({ key, el }) {
  i18nEditClose();
  const ex = trExamples(key);
  const box = document.createElement("div");
  box.className = "i18n-editor";
  box.setAttribute("translate", "no");
  box.innerHTML = `
    <div class="i18n-editor-head"><b>Sửa bản dịch</b>
      <button type="button" class="icon-ghost" data-ed="close" aria-label="Đóng">${icon("x")}</button></div>
    <div class="i18n-editor-label">Tiếng Việt</div>
    <div class="i18n-editor-src">${trSourceHtml(key, ex)}</div>
    <label class="i18n-editor-label" for="i18n-editor-de">Deutsch</label>
    <textarea id="i18n-editor-de" rows="3" maxlength="2000" placeholder="Nhập tiếng Đức (để trống = chưa dịch)">${esc(trShow(i18n.dict.get(key) || "", ex))}</textarea>
    ${ex.length ? `<p class="i18n-editor-note">Gõ y nguyên ${esc(ex.join(", "))} vào chỗ web tự điền số.</p>` : ""}
    <div class="i18n-editor-actions">
      <span class="muted">Ctrl + Enter để lưu</span>
      <button type="button" class="btn secondary sm" data-ed="close">Hủy</button>
      <button type="button" class="btn primary sm" data-ed="save">Lưu</button>
    </div>`;
  document.body.appendChild(box);
  i18nEdit.box = box;
  i18nEdit.target = el;
  el.classList.add("i18n-edit-target");
  i18nEditPlace(box, el);
  const area = box.querySelector("textarea");
  area.focus();
  area.select();
  box.addEventListener("click", (e) => {
    const act = e.target.closest("[data-ed]")?.dataset.ed;
    if (act === "close") i18nEditClose();
    else if (act === "save") i18nEditSave(key, area.value, box);
  });
  area.addEventListener("keydown", (e) => {
    if (e.key === "Enter" && (e.ctrlKey || e.metaKey)) { e.preventDefault(); i18nEditSave(key, area.value, box); }
  });
}

/**
 * Lưu bản dịch `text` của chữ `key` (bỏ đánh dấu bỏ qua): bản dịch thiếu ký hiệu chỗ điền số thì báo và không lưu.
 * Lưu xong nạp lại từ điển và dịch lại cả trang để thấy ngay (biểu đồ đổi khi trang vẽ lại), rồi đóng ô sửa.
 */
async function i18nEditSave(key, text, box) {
  const ex = trExamples(key);
  const de = trParse(text.trim(), ex);
  const missing = de ? trMissing(de, ex) : [];
  if (missing.length) { toast(`Bản dịch thiếu chỗ điền số: ${missing.join(", ")}. Gõ thêm đúng ký hiệu tô màu.`); return; }
  const btn = box.querySelector('[data-ed="save"]');
  btn.disabled = true;
  try {
    i18nSetDictionary(await api("/translations", { method: "PUT", body: [{ source: key, de, ignored: false }] }));
    i18nApply(document.body);
    i18nTitle();
    i18nEditClose();
    toast(!de ? "Đã xóa bản dịch: chữ này hiện tiếng Việt." : i18n.lang === "de" ? "Đã lưu bản dịch." : "Đã lưu bản dịch (chuyển sang DE để thấy trên trang).");
  } catch (e) {
    toast(e.message);
    btn.disabled = false;
  }
}

/**
 * Tạo nút bật / tắt (đặt trước nút đổi ngôn ngữ trên thanh trên; không có thanh trên thì nổi ở góc dưới) và gắn sự kiện trên toàn trang: khi đang bật, chặn mọi cú bấm vào trang (trừ nút và ô sửa) để nhấn
 * đúp không chạy chức năng; nhấn đúp mở ô sửa cho chữ dưới con trỏ, chỗ không có chữ giao diện thì báo; Esc đóng ô sửa.
 */
function i18nEditInit() {
  const btn = document.createElement("button");
  btn.type = "button";
  btn.className = "i18n-edit-toggle";
  btn.setAttribute("translate", "no");
  const lang = document.getElementById("lang-toggle");
  if (lang) lang.before(btn);
  else {
    btn.classList.add("is-floating");
    document.body.appendChild(btn);
  }
  i18nEditRenderToggle();
  btn.addEventListener("click", () => i18nEditSet(!i18nEdit.on));
  document.addEventListener("click", (e) => {
    if (!i18nEdit.on || i18nEditOwn(e.target)) return;
    e.preventDefault();
    e.stopPropagation();
  }, true);
  document.addEventListener("dblclick", (e) => {
    if (!i18nEdit.on || i18nEditOwn(e.target)) return;
    e.preventDefault();
    e.stopPropagation();
    window.getSelection()?.removeAllRanges();
    const hit = i18nEditHit(e);
    if (hit) i18nEditOpen(hit);
    else toast("Chỗ này không có chữ giao diện để dịch (dữ liệu, số liệu hoặc tên do bạn tự đặt).");
  }, true);
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && i18nEdit.box) i18nEditClose();
  });
}
