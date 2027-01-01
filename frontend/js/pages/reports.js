// Trang Báo cáo (#/reports): thu chi theo kỳ, lọc theo loại / nhóm, biểu đồ, xuất Excel / PDF.
/** Trang Báo cáo; `charts` = biểu đồ đang vẽ, `report` = số liệu đang hiện (dùng khi xuất file). */
const ReportsPage = {
  state: null,
  charts: [],

  /**
   * Trạng thái ban đầu: kỳ, loại khoản, nguồn; sel = id các loại thu / chi đang chọn (rỗng = tất cả); group = id nhóm
   * đang áp dụng. Biểu đồ chỉ chạy hiệu ứng lần đầu vào trang; đổi bộ lọc sau đó vẽ ngay, không nhấp nháy.
   */
  init() {
    this.state = { range: null, kind: "ALL", src: "", sel: [], group: "", pickOpen: false, groupsOpen: false, xlsOpen: false };
    this.cur = { from: "", to: "" };
    this.calm = false;
  },

  /**
   * Khoản thu / chi trong kỳ `from`–`to` theo nguồn và loại giao dịch đang chọn, chưa lọc theo loại / nhóm loại (dùng
   * cho build và cho sheet riêng từng nhóm khi xuất Excel).
   */
  baseRows(from, to) {
    const s = this.state;
    let inc = store.incomes.filter((x) => inRange(x.incomeDate, from, to));
    let exp = store.expenses.filter((x) => inRange(x.expenseDate, from, to));
    if (s.src) {
      inc = inc.filter((x) => x.source === s.src);
      exp = exp.filter((x) => x.source === s.src);
    }
    if (s.kind === "INCOME") exp = [];
    if (s.kind === "EXPENSE") inc = [];
    return { inc, exp };
  },

  /**
   * Sheet riêng của các nhóm loại có id trong `ids` khi xuất Excel: mỗi nhóm { name, inc, exp } gồm các khoản trong kỳ
   * `from`–`to` (theo nguồn, loại giao dịch đang chọn) thuộc các loại của nhóm; không theo loại đang tick ở trang.
   */
  groupSheets(ids, from, to) {
    const { inc, exp } = this.baseRows(from, to);
    return CATEGORY_GROUPS.filter((g) => ids.includes(String(g.id))).map((g) => {
      const cats = new Set(g.categoryIds);
      return { name: g.name, inc: inc.filter((x) => cats.has(x.categoryId)), exp: exp.filter((x) => cats.has(x.categoryId)) };
    });
  },

  /**
   * Lọc khoản thu / chi theo kỳ `from`–`to` và các bộ lọc đang chọn (loại giao dịch, nguồn, loại / nhóm loại). Đã chọn
   * loại (hoặc nhóm) thì chỉ giữ các khoản thuộc những loại đó, ở cả phía thu và chi. Trả về { inc, exp, report } —
   * `report` là số liệu dùng cho trang và cho xuất Excel / PDF.
   */
  build(from, to) {
    const s = this.state;
    let { inc, exp } = this.baseRows(from, to);
    const sel = new Set(s.sel);
    if (sel.size) {
      inc = inc.filter((x) => sel.has(x.categoryId));
      exp = exp.filter((x) => sel.has(x.categoryId));
    }
    const kindLabel = { ALL: "Tất cả giao dịch", INCOME: "Chỉ khoản thu", EXPENSE: "Chỉ khoản chi" }[s.kind];
    const group = CATEGORY_GROUPS.find((g) => String(g.id) === String(s.group));
    const selNames = [...INCOME_CATEGORIES, ...EXPENSE_CATEGORIES].filter((c) => sel.has(c.id)).map((c) => c.name);
    const catLabel = group ? `Nhóm: ${group.name}` : selNames.length ? `Loại: ${selNames.join(", ")}` : "";
    const report = reportData({
      from, to, ccy: store.ccy, inc, exp,
      filterLabel: [kindLabel, catLabel, s.src ? `Nguồn: ${sourceLabel(s.src)}` : ""].filter(Boolean).join(" · "),
      filter: { kind: s.kind, group: group?.name || "", cats: group ? [] : selNames, src: s.src || "" },
    });
    return { inc, exp, report };
  },

  /**
   * Địa chỉ trang Khoản thu (`kind` = "INCOME") hoặc Khoản chi kèm đúng bộ lọc đang xem: kỳ, nguồn và các loại đang
   * chọn thuộc phía đó; truyền `catIds` thì lọc riêng các loại này ("none" = chưa phân nhóm). Trả về "" khi bộ lọc
   * đang bỏ hẳn phía đó (không có gì để mở).
   */
  drillHref(kind, catIds) {
    const s = this.state;
    if ((kind === "INCOME" && s.kind === "EXPENSE") || (kind === "EXPENSE" && s.kind === "INCOME")) return "";
    let ids = catIds;
    if (!ids && s.sel.length) {
      const own = (kind === "INCOME" ? INCOME_CATEGORIES : EXPENSE_CATEGORIES).map((c) => c.id);
      ids = s.sel.filter((id) => own.includes(id));
      if (!ids.length) return "";
    }
    const p = new URLSearchParams();
    if (this.cur.from) p.set("from", this.cur.from);
    if (this.cur.to) p.set("to", this.cur.to);
    if (s.src) p.set("src", s.src);
    if (ids?.length) p.set("cats", ids.join(","));
    return `#/${kind === "INCOME" ? "incomes" : "expenses"}?${p}`;
  },

  /**
   * Bọc `inner` thành link mở tab mới tới trang Khoản thu / chi tương ứng (`href` từ drillHref); `href` rỗng thì trả
   * về thẻ thường. `cls` là class của thẻ.
   */
  drillTag(href, cls, inner, title) {
    return href
      ? `<a class="${cls} is-link" href="${esc(href)}" target="_blank" rel="noopener" title="${esc(title)}">${inner}</a>`
      : `<div class="${cls}">${inner}</div>`;
  },

  /**
   * Ô tổng liên quan cả thu lẫn chi (lợi nhuận ròng, số giao dịch): bấm vào ô mở 1 tab mới tới trang Thu & chi — trong
   * đó có 2 tab con Khoản thu / Khoản chi cùng bộ lọc đang xem (trình duyệt chỉ cho mở 1 tab mỗi lần bấm nên không mở
   * 2 tab riêng). Trong ô có thêm 2 nút mở riêng từng trang. Bộ lọc đang bỏ hẳn một phía thì ô mở thẳng phía còn lại.
   * `help`: các dòng cách tính cho nút "?".
   */
  drillBothHtml(label, value, help) {
    const inner = `
      ${helpTipHtml(label, help)}
      <div class="rpt-kpi-label">${esc(label)}</div>
      <div class="rpt-kpi-value num">${esc(value)}</div>`;
    const links = [["INCOME", "Khoản thu"], ["EXPENSE", "Khoản chi"]]
      .map(([kind, name]) => [this.drillHref(kind), name])
      .filter(([href]) => href);
    if (links.length < 2) return this.drillTag(links[0]?.[0] || "", "card rpt-kpi", inner, `Mở danh sách ${links[0]?.[1].toLowerCase() || ""} theo bộ lọc này ở tab mới`);
    const params = new URLSearchParams(links[0][0].split("?")[1]);
    const cats = [...new Set(links.flatMap(([href]) => (new URLSearchParams(href.split("?")[1]).get("cats") || "").split(",").filter(Boolean)))];
    if (cats.length) params.set("cats", cats.join(","));
    params.set("tab", "inc");
    return `
      <div class="card rpt-kpi is-link rpt-kpi-both">
        <a class="rpt-kpi-cover" href="${esc(`#/ledger?${params}`)}" target="_blank" rel="noopener" title="Mở khoản thu và khoản chi theo bộ lọc này ở tab mới" aria-label="${esc(label)}"></a>
        ${inner}
        <div class="rpt-kpi-links">
          ${links.map(([href, name]) => `<a href="${esc(href)}" target="_blank" rel="noopener" title="Chỉ mở ${name.toLowerCase()}">${name} ${icon("external-link", 12)}</a>`).join("")}
        </div>
      </div>`;
  },

  /**
   * Lựa chọn xuất Excel lần trước (sheet, cột, nhóm xuất sheet riêng) nhớ ở trình duyệt; chưa có thì đủ sheet, các cột
   * chính và nhóm đang áp dụng ở trang (nếu có). Bản nhớ cũ có thể còn các sheet đã bỏ (Tổng quan, Theo ngày…) nên chỉ
   * giữ sheet còn xuất được; không còn sheet nào thì chọn lại đủ. Nhóm đã xóa thì bỏ khỏi lựa chọn.
   */
  xlsPrefs() {
    const sheets = EXCEL_SHEETS.map(([k]) => k);
    const groupIds = CATEGORY_GROUPS.map((g) => String(g.id));
    const current = groupIds.includes(String(this.state.group)) ? [String(this.state.group)] : [];
    const prefs = { sheets, incCols: excelDefaultCols(EXCEL_INCOME_COLS), expCols: excelDefaultCols(EXCEL_EXPENSE_COLS), groups: current };
    try {
      const v = JSON.parse(localStorage.getItem("fm_report_excel") || "null");
      if (v && Array.isArray(v.sheets) && Array.isArray(v.incCols) && Array.isArray(v.expCols)) {
        const kept = v.sheets.filter((k) => sheets.includes(k));
        const groups = Array.isArray(v.groups) ? v.groups.map(String).filter((id) => groupIds.includes(id)) : current;
        return { sheets: kept, incCols: v.incCols, expCols: v.expCols, groups, ...(kept.length || groups.length ? {} : { sheets }) };
      }
    } catch (e) {
      console.warn(e);
    }
    return prefs;
  },

  /**
   * Cửa sổ xuất Excel tùy chọn: khoảng ngày (gõ hoặc chọn nhanh), sheet Khoản thu / Khoản chi cần xuất, các nhóm loại
   * xuất thành sheet riêng, các cột của bảng khoản thu / chi (ẩn khi không sheet nào dùng tới, xem xlsSyncSections); cuối cửa sổ có 2 nút Excel (VI) / Excel (DE) để xuất file tiếng Việt hoặc tiếng
   * Đức. Các bộ lọc khác lấy theo trang Báo cáo đang chọn. Tick chỉ đổi trên form, đọc lúc bấm xuất nên không vẽ lại
   * trang.
   */
  xlsModalHtml() {
    if (!this.state.xlsOpen) return "";
    const p = this.xlsPrefs();
    const item = (name, value, label, on) => `
      <label class="rpt-pick-item"><input type="checkbox" name="${name}" value="${value}"${on ? " checked" : ""} /> <span>${esc(label)}</span></label>`;
    const colSec = (sheet, name, title, defs, picked) => `
      <section class="xls-sec" data-xls-sec="${sheet}"${p.sheets.includes(sheet) || p.groups.length ? "" : " hidden"}>
        <div class="rpt-pick-head"><b>${title}</b>
          <span class="xls-links">
            <button type="button" class="link-btn" data-action="xls-cols" data-sheet="${sheet}" data-mode="all">Chọn hết</button>
            <button type="button" class="link-btn" data-action="xls-cols" data-sheet="${sheet}" data-mode="default">Mặc định</button>
            <button type="button" class="link-btn" data-action="xls-cols" data-sheet="${sheet}" data-mode="none">Bỏ hết</button>
          </span>
        </div>
        <div class="xls-grid">${defs.map((c) => item(name, c.key, c.header, picked.includes(c.key))).join("")}</div>
      </section>`;
    const quick = [["view", "Theo kỳ đang xem"], ["month", "Tháng này"], ["prev", "Tháng trước"], ["year", "Năm nay"], ["all", "Toàn bộ"]];
    const on = this.xlsRangeKey(this.cur.from, this.cur.to);
    return `
      <div class="modal-back open">
        <form class="modal xls-modal" data-form="xls">
          <div class="gm2-head">
            <h3>${icon("file-spreadsheet", 17)} Xuất Excel tùy chọn</h3>
            <button class="icon-ghost" type="button" aria-label="Đóng" data-action="xls-close">${icon("x")}</button>
          </div>
          <div class="xls-body">
            <section class="xls-sec">
              <div class="rpt-pick-head"><b>Thời gian</b></div>
              <div class="xls-range">
                <div class="rpt-range">
                  ${dateFieldHtml("xls-from", this.cur.from, 'name="from"', "Từ ngày")}
                  <span class="rpt-range-sep">→</span>
                  ${dateFieldHtml("xls-to", this.cur.to, 'name="to"', "Đến ngày")}
                </div>
                <div class="xls-quick">${quick.map(([k, l]) => `<button type="button" class="rpt-seg-btn${k === on ? " on" : ""}" data-action="xls-range" data-range="${k}">${l}</button>`).join("")}</div>
              </div>
              <p class="muted xls-note">Bộ lọc khác theo trang Báo cáo: ${esc(this.report?.filterLabel || "")}</p>
            </section>
            <section class="xls-sec">
              <div class="rpt-pick-head"><b>Sheet</b></div>
              <div class="xls-grid">${EXCEL_SHEETS.map(([k, l]) => item("sheet", k, l, p.sheets.includes(k))).join("")}</div>
            </section>
            <section class="xls-sec">
              <div class="rpt-pick-head"><b>Sheet riêng theo nhóm</b></div>
              ${CATEGORY_GROUPS.length
                ? `<div class="xls-grid">${CATEGORY_GROUPS.map((g) => `
                    <label class="rpt-pick-item"><input type="checkbox" name="group" value="${g.id}"${p.groups.includes(String(g.id)) ? " checked" : ""} /> <span translate="no">${esc(g.name)}</span> <span class="muted">(${g.categoryIds.length})</span></label>`).join("")}</div>
                  <p class="muted xls-note">Mỗi nhóm được tick thành một sheet mang tên nhóm, gồm khoản thu và khoản chi thuộc các loại của nhóm (theo thời gian, loại giao dịch và nguồn đang chọn), cuối sheet có tổng thu, tổng chi và chênh lệch.</p>`
                : '<p class="muted xls-note">Chưa có nhóm loại nào. Tạo nhóm bằng nút bánh răng cạnh ô Nhóm ở trang Báo cáo.</p>'}
            </section>
            ${colSec("inc", "incCol", "Cột bảng Khoản thu", EXCEL_INCOME_COLS, p.incCols)}
            ${colSec("exp", "expCol", "Cột bảng Khoản chi", EXCEL_EXPENSE_COLS, p.expCols)}
          </div>
          <div class="modal-actions">
            <button class="btn secondary" type="button" data-action="xls-close">Hủy</button>
            <button class="btn primary" type="submit" name="lang" value="vi" title="Xuất file Excel tiếng Việt (.xlsx)">${icon("file-spreadsheet", 15)} <span translate="no">Excel (VI)</span></button>
            <button class="btn primary" type="submit" name="lang" value="de" title="Xuất file Excel tiếng Đức (.de.xlsx)">${icon("file-spreadsheet", 15)} <span translate="no">Excel (DE)</span></button>
          </div>
        </form>
      </div>`;
  },

  /**
   * Hiện / ẩn phần chọn cột của bảng Khoản thu, Khoản chi trong cửa sổ xuất Excel: hiện khi sheet đó được tick hoặc có
   * ít nhất một nhóm được tick (sheet nhóm dùng cả hai bảng).
   */
  xlsSyncSections(root) {
    const modal = root.querySelector(".xls-modal");
    if (!modal) return;
    const anyGroup = modal.querySelector('input[name="group"]:checked') != null;
    modal.querySelectorAll('input[name="sheet"]').forEach((cb) => {
      const sec = modal.querySelector(`[data-xls-sec="${cb.value}"]`);
      if (sec) sec.hidden = !cb.checked && !anyGroup;
    });
  },

  /** Khoảng ngày [từ, đến] của các nút chọn nhanh trong cửa sổ xuất Excel. */
  xlsRanges() {
    const now = new Date();
    const ym = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}`;
    const prev = new Date(now.getFullYear(), now.getMonth() - 1, 1);
    return {
      view: [this.cur.from, this.cur.to],
      month: [`${ym(now)}-01`, lastDayOfMonth(ym(now))],
      prev: [`${ym(prev)}-01`, lastDayOfMonth(ym(prev))],
      year: [`${now.getFullYear()}-01-01`, `${now.getFullYear()}-12-31`],
      all: [this.cur.spanFrom, this.cur.spanTo],
    };
  },

  /** Nút chọn nhanh khớp đúng khoảng ngày `from` – `to` (nhiều nút cùng khớp thì lấy nút đứng trước); không nút nào thì null. */
  xlsRangeKey(from, to) {
    const hit = Object.entries(this.xlsRanges()).find(([, [f, t]]) => (f || "") === (from || "") && (t || "") === (to || ""));
    return hit ? hit[0] : null;
  },

  /** Tô xanh nút chọn nhanh khớp với khoảng ngày đang có trong cửa sổ xuất Excel (gõ tay cũng tô nếu khớp). */
  markXlsRange(root) {
    const val = (name) => root.querySelector(`.xls-modal input[name="${name}"]`)?.value || "";
    const key = this.xlsRangeKey(val("from"), val("to"));
    root.querySelectorAll('.xls-quick [data-action="xls-range"]').forEach((b) => b.classList.toggle("on", b.dataset.range === key));
  },

  /** Đặt khoảng ngày trong cửa sổ xuất Excel theo nút chọn nhanh `key` (cả ô gõ dd/mm/yyyy và ô ngày ẩn), rồi tô nút đó. */
  setXlsRange(root, key) {
    const ranges = this.xlsRanges();
    const [from, to] = ranges[key] || ranges.view;
    [["from", from], ["to", to]].forEach(([name, iso]) => {
      const native = root.querySelector(`.xls-modal input[name="${name}"]`);
      if (!native) return;
      native.value = iso || "";
      native.closest(".date-field").querySelector(".date-text").value = dmy(iso || "");
    });
    root.querySelectorAll('.xls-quick [data-action="xls-range"]').forEach((b) => b.classList.toggle("on", b.dataset.range === key));
  },

  /**
   * Xuất Excel theo cửa sổ tùy chọn bằng ngôn ngữ của nút vừa bấm (`submitter`: Excel (VI) / Excel (DE)): kiểm tra
   * khoảng ngày và sheet / nhóm, nhớ lựa chọn sheet / cột / nhóm cho lần sau, lọc lại số liệu theo khoảng ngày đã chọn (kèm
   * sheet riêng của các nhóm đã tick) rồi tải file;
   * xong thì đóng cửa sổ. Trong lúc xuất khóa cả 2 nút; nhãn nút gắn translate="no" nên bỏ tạm khi hiện "Đang xuất…"
   * để chữ này vẫn được dịch, lỗi thì trả lại nhãn cũ.
   */
  async exportCustom(root, form, submitter) {
    const fd = new FormData(form);
    const from = String(fd.get("from") || "");
    const to = String(fd.get("to") || "");
    if (from && to && from > to) { toast("Từ ngày phải trước hoặc bằng đến ngày."); return; }
    const opts = {
      sheets: fd.getAll("sheet").map(String), incCols: fd.getAll("incCol").map(String), expCols: fd.getAll("expCol").map(String),
      groups: fd.getAll("group").map(String),
    };
    if (!opts.sheets.length && !opts.groups.length) { toast("Chọn ít nhất một sheet hoặc một nhóm để xuất."); return; }
    try { localStorage.setItem("fm_report_excel", JSON.stringify(opts)); } catch (e) { console.warn(e); }
    const { report } = this.build(from, to);
    const groups = this.groupSheets(opts.groups, from, to);
    const hasMain = opts.sheets.some((k) => (k === "inc" ? report.inc : report.exp).length);
    const hasGroup = groups.some((g) => g.inc.length || g.exp.length);
    if (!hasMain && !hasGroup) { toast("Không có dữ liệu trong khoảng ngày đã chọn để xuất."); return; }
    const btn = submitter || form.querySelector('[type="submit"]');
    const buttons = form.querySelectorAll('[type="submit"]');
    const label = btn.querySelector("span");
    const old = label.textContent;
    buttons.forEach((b) => { b.disabled = true; });
    label.removeAttribute("translate");
    label.textContent = "Đang xuất…";
    try {
      await exportReportExcel(report, { ...opts, groups, lang: btn.value === "de" ? "de" : "vi" });
      toast("Đã xuất báo cáo Excel");
      this.state.xlsOpen = false;
      this.render(root);
    } catch (e) {
      console.error(e);
      toast(e.message || "Xuất báo cáo thất bại");
      buttons.forEach((b) => { b.disabled = false; });
      label.setAttribute("translate", "no");
      label.textContent = old;
    }
  },

  /**
   * Cập nhật riêng khung chọn loại khi đang tick (không vẽ lại cả trang → số liệu, biểu đồ không nháy).
   * Bộ lọc được áp dụng khi đóng khung (Xong / bấm ra ngoài).
   */
  refreshPick(root) {
    const s = this.state;
    const sel = new Set(s.sel);
    const wrap = root.querySelector(".rpt-pick-wrap");
    const old = wrap?.querySelector(".rpt-pick-panel");
    if (!old) return;
    const btn = wrap.querySelector(".rpt-pick-btn");
    btn.classList.toggle("on", sel.size > 0);
    btn.querySelector("span").textContent = sel.size ? `Đã chọn ${sel.size} loại` : "Tất cả loại";
    const groupSelect = root.querySelector('[data-field="group"]');
    if (groupSelect) groupSelect.value = s.group;
    const scroll = old.querySelector(".rpt-pick-cols")?.scrollTop || 0;
    const draftName = old.querySelector("#rpt-new-group")?.value || "";
    const left = old.style.left;
    old.outerHTML = this.pickPanelHtml(sel);
    const panel = wrap.querySelector(".rpt-pick-panel");
    panel.style.left = left;
    panel.querySelector(".rpt-pick-cols").scrollTop = scroll;
    panel.querySelector("#rpt-new-group").value = draftName;
  },

  /** Hủy các biểu đồ đang vẽ. */
  destroy() {
    this.charts.forEach((c) => c.destroy());
    this.charts = [];
  },

  /**
   * Xuất báo cáo đang xem ra PDF; không có dữ liệu thì báo; nút hiện "Đang xuất…" trong lúc chờ.
   */
  async exportReport(btn) {
    const r = this.report;
    if (!r || (!r.inc.length && !r.exp.length)) {
      toast("Không có dữ liệu trong kỳ đã chọn để xuất.");
      return;
    }
    const label = btn.querySelector("span");
    const old = label.textContent;
    btn.disabled = true;
    label.textContent = "Đang xuất…";
    try {
      await exportReportPdf(r);
      toast("Đã xuất báo cáo PDF");
    } catch (e) {
      console.error(e);
      toast(e.message || "Xuất báo cáo thất bại");
    } finally {
      btn.disabled = false;
      label.textContent = old;
    }
  },

  /** Danh sách tick chọn nhiều loại thu / loại chi. */
  pickPanelHtml(sel) {
    const s = this.state;
    const col = (kind, title, cats) => `
      <div class="rpt-pick-col">
        <div class="rpt-pick-head"><b>${title}</b>
          <button type="button" class="link-btn" data-action="pick-all" data-kind="${kind}">${cats.length && cats.every((c) => sel.has(c.id)) ? "Bỏ hết" : "Chọn hết"}</button>
        </div>
        ${cats.map((c) => `
          <label class="rpt-pick-item"><input type="checkbox" data-pick="${c.id}"${sel.has(c.id) ? " checked" : ""} /> <span>${esc(c.name)}</span></label>`).join("")
          || '<span class="muted">Chưa có loại nào.</span>'}
      </div>`;
    return `
      <div class="rpt-pick-panel">
        <div class="rpt-pick-cols">
          ${s.kind !== "EXPENSE" ? col("INCOME", "Nhóm sản phẩm", INCOME_CATEGORIES) : ""}
          ${s.kind !== "INCOME" ? col("EXPENSE", "Loại chi", EXPENSE_CATEGORIES) : ""}
        </div>
        <div class="rpt-pick-foot">
          <input type="text" class="toolbar-ctrl" id="rpt-new-group" placeholder="Tên nhóm, VD: Chi phí Etsy" maxlength="150" />
          <button type="button" class="btn secondary sm" data-action="pick-save"${sel.size ? "" : " disabled"}>${icon("plus", 13)} Lưu thành nhóm</button>
          <span class="rpt-pick-spacer"></span>
          <button type="button" class="btn ghost sm" data-action="pick-clear">Bỏ chọn</button>
          <button type="button" class="btn primary sm" data-action="pick-close">Xong</button>
        </div>
      </div>`;
  },

  /**
   * Quản lý nhóm dạng danh sách – chi tiết: bên trái là các nhóm (tìm, thêm), bên phải là nhóm đang chọn
   * (đổi tên, xóa, tick loại thu / loại chi). Nhiều nhóm vẫn dễ nhìn, không phình thành bảng nhiều cột.
   */
  groupsModalHtml() {
    const s = this.state;
    if (!s.groupsOpen) return "";
    const groups = CATEGORY_GROUPS;
    const cur = groups.find((g) => g.id === s.groupSel) || groups[0];
    const catSection = (kind, title, cats) => {
      const all = cats.length > 0 && cats.every((c) => cur.categoryIds.includes(c.id));
      return `
        <div class="gm-sec">
          <div class="gm-sec-head">
            <b>${title}</b> <span class="muted">${cats.filter((c) => cur.categoryIds.includes(c.id)).length}/${cats.length}</span>
            <button type="button" class="link-btn" data-action="gm-all" data-kind="${kind}" data-on="${all ? "0" : "1"}">${all ? "Bỏ hết" : "Chọn hết"}</button>
          </div>
          <div class="gm-cats">
            ${cats.map((c) => `
              <label class="gm-cat-chip${cur.categoryIds.includes(c.id) ? " on" : ""}" data-name="${esc(c.name.toLowerCase())}">
                <input type="checkbox" data-gm-group="${cur.id}" data-gm-cat="${c.id}"${cur.categoryIds.includes(c.id) ? " checked" : ""} />
                <span>${esc(c.name)}</span>
              </label>`).join("") || '<span class="muted">Chưa có loại nào.</span>'}
          </div>
        </div>`;
    };
    return `
      <div class="modal-back open">
        <div class="modal groups-modal gm2">
          <div class="gm2-head">
            <h3>${icon("columns-3", 17)} Nhóm loại thu / loại chi</h3>
            <button class="icon-ghost" type="button" aria-label="Đóng" data-action="groups-close">${icon("x")}</button>
          </div>
          <div class="gm2-body">
            <aside class="gm2-list">
              <form class="gm2-add" data-form="group-add">
                <input name="name" placeholder="Tên nhóm mới…" maxlength="150" required aria-label="Tên nhóm mới" />
                <button class="btn primary sm" type="submit" title="Thêm nhóm">${icon("plus", 14)}</button>
              </form>
              ${groups.length > 6 ? `<input class="gm2-search" data-gq placeholder="Tìm nhóm…" aria-label="Tìm nhóm" />` : ""}
              <ul class="gm2-groups">
                ${groups.map((g) => `
                  <li><button type="button" class="gm2-group${cur && g.id === cur.id ? " on" : ""}" data-action="group-pick" data-id="${g.id}" data-name="${esc(g.name.toLowerCase())}">
                    <span class="gm2-group-name">${esc(g.name)}</span><span class="gm2-count">${g.categoryIds.length}</span>
                  </button></li>`).join("") || '<li class="muted gm2-empty">Chưa có nhóm nào.</li>'}
              </ul>
            </aside>
            <section class="gm2-detail">
              ${cur ? `
                <div class="gm2-detail-head">
                  <input class="gm2-name" data-group-name="${cur.id}" value="${esc(cur.name)}" maxlength="150" aria-label="Tên nhóm" />
                  <button type="button" class="btn ghost sm danger-text" data-action="group-del" data-id="${cur.id}">${icon("trash-2", 14)} Xóa nhóm</button>
                </div>
                <input class="gm2-search" data-cq placeholder="Tìm loại thu / loại chi…" aria-label="Tìm loại" />
                ${catSection("INCOME", "Nhóm sản phẩm", INCOME_CATEGORIES)}
                ${catSection("EXPENSE", "Loại chi", EXPENSE_CATEGORIES)}`
                : '<div class="gm2-empty-detail muted">Nhập tên ở ô bên trái rồi bấm <b>+</b> để tạo nhóm đầu tiên.</div>'}
            </section>
          </div>
        </div>
      </div>`;
  },

  /** Chọn hết / bỏ hết loại thu (hoặc loại chi) trong nhóm đang mở. */
  async setGroupKind(kind, on) {
    const g = CATEGORY_GROUPS.find((x) => x.id === this.state.groupSel) || CATEGORY_GROUPS[0];
    if (!g) return;
    const ids = (kind === "INCOME" ? INCOME_CATEGORIES : EXPENSE_CATEGORIES).map((c) => c.id);
    const categoryIds = on ? [...new Set([...g.categoryIds, ...ids])] : g.categoryIds.filter((x) => !ids.includes(x));
    if (String(this.state.group) === String(g.id)) this.state.sel = categoryIds;
    await updateGroup(g.id, { categoryIds });
  },

  /**
   * Thêm / bỏ một loại khỏi nhóm. Nhóm đang áp dụng trong bộ lọc thì cập nhật luôn danh sách loại đang chọn.
   */
  async toggleGroupCat(groupId, catId, checked) {
    const g = CATEGORY_GROUPS.find((x) => x.id === groupId);
    if (!g) return;
    const categoryIds = checked ? [...new Set([...g.categoryIds, catId])] : g.categoryIds.filter((x) => x !== catId);
    if (String(this.state.group) === String(groupId)) this.state.sel = categoryIds;
    await updateGroup(groupId, { categoryIds });
  },

  /**
   * Hỏi xác nhận rồi xóa nhóm (các loại trong nhóm không bị ảnh hưởng); nhóm đang áp dụng thì bỏ áp dụng.
   */
  deleteGroup(id) {
    const g = CATEGORY_GROUPS.find((x) => x.id === id);
    openConfirm(`Xóa nhóm "${g?.name}"? Các loại thu / chi trong nhóm không bị ảnh hưởng.`, async () => {
      if (String(this.state.group) === String(id)) { this.state.group = ""; this.state.sel = []; }
      if (await removeGroup(id)) toast(`Đã xóa nhóm "${g?.name}"`);
    }, { title: "Xóa nhóm" });
  },

  /** Lưu các loại đang chọn thành một nhóm mới với tên vừa gõ. */
  async saveSelectionAsGroup(root) {
    const s = this.state;
    const input = root.querySelector("#rpt-new-group");
    const name = input?.value.trim();
    if (!name) { toast("Nhập tên nhóm trước khi lưu."); input?.focus(); return; }
    s.pickOpen = false;
    const res = await addGroup(name, s.sel);
    if (res?.id) {
      s.group = String(res.id);
      toast(`Đã lưu nhóm "${name}"`);
      this.render(root);
    }
  },

  /**
   * Vẽ trang. Đã chọn loại (hoặc nhóm) thì chỉ giữ các khoản thuộc những loại đó, ở cả phía thu và chi; số liệu dùng
   * cho xuất Excel / PDF lấy đúng theo bộ lọc này. Vẽ lại vẫn giữ chỗ đang cuộn trong cửa sổ nhóm và trên trang; khung
   * chọn loại không được tràn mép phải màn hình (dịch sang trái, chừa lề 16px). Sự kiện: bấm ra ngoài khung chọn loại
   * thì đóng và áp dụng; trong khung đang mở chỉ cập nhật khung; tìm nhóm / loại trong cửa sổ nhóm chỉ ẩn hiện, không
   * vẽ lại (giữ con trỏ trong ô tìm).
   */
  render(root) {
    this.destroy();
    const s = this.state;
    const { incomes, expenses, ccy } = store;
    const sel = new Set(s.sel);
    const colors = CHART_PALETTE;

    const allMonths = [...new Set([...incomes.map((x) => x.incomeDate), ...expenses.map((x) => x.expenseDate)].filter(Boolean).map((d) => d.slice(0, 7)))].sort();
    const spanFrom = allMonths.length ? `${allMonths[0]}-01` : "";
    const spanTo = allMonths.length ? lastDayOfMonth(allMonths[allMonths.length - 1]) : "";
    const from = s.range ? s.range.from : spanFrom;
    const to = s.range ? s.range.to : spanTo;

    const { inc, exp, report } = this.build(from, to);
    this.report = report;
    this.cur = { from, to, spanFrom, spanTo };
    const { tin, tex, profit, averageIncome, incomeTax, monthly } = this.report;
    const incCats = groupCategories(inc, INCOME_CATEGORIES, ccy);
    const expCats = groupCategories(exp, EXPENSE_CATEGORIES, ccy);

    // ---- Thanh bộ lọc: chọn nhanh kỳ + khoảng ngày; bộ lọc chi tiết (ẩn/hiện); các bộ lọc đang áp dụng dạng thẻ.
    const seg = (key, items) => `
      <div class="rpt-seg" role="group">
        ${items.map(([v, l]) => `<button type="button" class="rpt-seg-btn${s[key] === v ? " on" : ""}" data-action="set" data-key="${key}" data-value="${v}">${l}</button>`).join("")}
      </div>`;
    const filterbar = `
      <div class="rpt-filterbar rpt-bar">
          <div class="rpt-bar-row rpt-bar-filters">
            <div class="rpt-ctl">
              <span>Thời gian</span>
              <div class="rpt-range">
                ${dateFieldHtml("rpt-from", from, 'data-field="from"', "Từ ngày")}
                <span class="rpt-range-sep">→</span>
                ${dateFieldHtml("rpt-to", to, 'data-field="to"', "Đến ngày")}
              </div>
            </div>
            <div class="rpt-ctl"><span>Giao dịch</span>${seg("kind", [["ALL", "Tất cả"], ["INCOME", "Thu"], ["EXPENSE", "Chi"]])}</div>
            <div class="rpt-ctl"><span>Nguồn</span>${seg("src", [["", "Tất cả"], ["MANUAL", "Nhập tay"], ["ETSY", "Etsy"]])}</div>
            <div class="rpt-ctl">
              <span>Nhóm loại</span>
              <div class="rpt-inline">
                <select class="rpt-select" data-field="group">${optionsHtml([["", "Không dùng nhóm"], ...CATEGORY_GROUPS.map((g) => [g.id, g.name])], s.group)}</select>
                <button type="button" class="rpt-icon-btn" data-action="groups-open" title="Quản lý nhóm (thêm, sửa, xóa)" aria-label="Quản lý nhóm">${icon("settings", 16)}</button>
              </div>
            </div>
            <div class="rpt-ctl rpt-pick-wrap">
              <span>Nhóm sản phẩm / loại chi</span>
              <button type="button" class="rpt-pick-btn${sel.size ? " on" : ""}" data-action="pick-toggle" aria-expanded="${s.pickOpen}">
                <span>${sel.size ? `Đã chọn ${sel.size} loại` : "Tất cả loại"}</span>${icon(s.pickOpen ? "chevron-up" : "chevron-down", 14)}
              </button>
              ${s.pickOpen ? this.pickPanelHtml(sel) : ""}
            </div>
          </div>
      </div>
      <div class="rpt-tabs-bar">
        <div class="rpt-tabs-actions">
          <button class="btn sm export-btn excel" type="button" data-action="xls-open" title="Chọn khoảng ngày, sheet, nhóm và cột rồi xuất Excel">
            ${icon("sliders-horizontal", 15)} <span>Excel tùy chọn</span>
          </button>
          <button class="btn sm export-btn pdf" type="button" data-action="export" data-format="pdf" title="Tải báo cáo dạng PDF">
            ${icon("file-down", 15)} <span>Xuất PDF</span>
          </button>
        </div>
      </div>`;

    // ---- Nội dung
    const mainKind = s.kind === "ALL" ? "BOTH" : s.kind;
    const f = (v) => fmtCcy(v, ccy);
    const fxNote = ccy === "EUR"
      ? "Khoản lưu bằng USD được quy sang EUR theo tỷ giá ngày / tháng của chính khoản đó rồi mới cộng; khoản lưu bằng EUR giữ nguyên số."
      : "Khoản lưu bằng EUR được quy sang USD theo tỷ giá ngày / tháng của chính khoản đó rồi mới cộng; khoản lưu bằng USD giữ nguyên số.";
    const filterNote = "Theo khoảng ngày và bộ lọc đang chọn ở trên.";
    const kpis = [
      [`Tổng doanh thu (${ccy})`, f(tin), "INCOME", [
        `Cộng số tiền trước thuế của ${inc.length} khoản thu = ${f(tin)}.`, fxNote, filterNote,
        "Bằng Tổng doanh thu (trước thuế) ở trang Khoản thu khi cùng bộ lọc.",
      ]],
      [`Lợi nhuận ròng (${ccy})`, f(profit), mainKind, [
        "Tổng doanh thu − Chi phí vận hành.",
        `= ${f(tin)} − ${f(tex)} = ${f(profit)}.`,
        "Trừ mọi khoản chi trong kỳ (tiền xưởng / ship, quảng cáo, phí Etsy, nguyên liệu…), nên khác Lợi nhuận ở trang Khoản thu (chỉ trừ tiền xưởng / ship của từng đơn).",
      ]],
      [`Chi phí vận hành (${ccy})`, f(tex), "EXPENSE", [
        `Cộng số tiền trước thuế của ${exp.length} khoản chi = ${f(tex)}.`, fxNote, filterNote,
        "Bằng Tổng chi phí (trước thuế) ở trang Khoản chi khi cùng bộ lọc.",
      ]],
      ["Số giao dịch", String(inc.length + exp.length), mainKind, [
        "Số khoản thu + số khoản chi.",
        `= ${inc.length} + ${exp.length} = ${inc.length + exp.length}.`, filterNote,
      ]],
      [`Doanh thu TB / khoản thu (${ccy})`, f(averageIncome), "INCOME", [
        "Tổng doanh thu ÷ số khoản thu.",
        `= ${f(tin)} ÷ ${inc.length} = ${f(averageIncome)}.`,
      ]],
      [`Thuế đầu ra ước tính (${ccy})`, f(incomeTax), "INCOME", [
        "Cộng (sau thuế − trước thuế) của từng khoản thu.",
        `= ${f(round2(tin + incomeTax))} − ${f(tin)} = ${f(incomeTax)}.`,
        "Bằng phần Thuế ở ô Tổng sau thuế của trang Khoản thu khi cùng bộ lọc.", fxNote,
      ]],
    ];
    const listName = (kind) => (kind === "INCOME" ? "khoản thu" : "khoản chi");
    const catHref = (kind, name) => {
      const list = kind === "INCOME" ? INCOME_CATEGORIES : EXPENSE_CATEGORIES;
      const id = name === NO_GROUP ? "none" : list.find((c) => c.name === name)?.id;
      return id == null ? "" : this.drillHref(kind, [id]);
    };
    const topRows = inc.filter((x) => x.orderCode || x.productQty).sort((a, b) => Number(b.amount) - Number(a.amount)).slice(0, 5);
    const content = `
      <div class="kpis rpt-kpis">
        ${kpis.map(([label, value, kind, help]) => kind === "BOTH" ? this.drillBothHtml(label, value, help) : this.drillTag(this.drillHref(kind), "card rpt-kpi", `
            ${helpTipHtml(label, help)}
            <div class="rpt-kpi-label">${esc(label)}</div>
            <div class="rpt-kpi-value num">${esc(value)}</div>`, `Mở danh sách ${listName(kind)} theo bộ lọc này ở tab mới`)).join("")}
      </div>
      <div class="rpt-split">
        <article class="card">
          <div class="card-head">
            <div><h3 class="section-title">Xu hướng Tài chính</h3><p class="muted">Doanh thu và chi phí theo kỳ đã chọn · ${ccy}</p></div>
            <div class="legend"><span><i class="dot" style="background: ${CHART_INCOME}"></i>Doanh thu</span><span><i class="dot" style="background: ${CHART_EXPENSE}"></i>Chi phí</span></div>
          </div>
          <div class="chart-wrap rpt-trend"><canvas id="rpt-trend"></canvas></div>
        </article>
        <article class="card">
          <h3 class="section-title">Cơ cấu Doanh mục</h3>
          <p class="muted" style="margin-bottom: 12px">Tỷ trọng doanh thu theo nhóm sản phẩm</p>
          <div class="donut-row">
            <div class="chart-donut"><canvas id="rpt-pie"></canvas></div>
            <div class="donut-legend-side">
              ${incCats.map((d, i) => this.drillTag(catHref("INCOME", d.name), "rpt-legend-row", `
                <span><i class="swatch" style="background: ${colors[i % colors.length]}"></i><span translate="no">${esc(d.name)}</span></span><b>${tin ? Math.round((d.amount / tin) * 100) : 0}% · ${esc(fmtCcy(d.amount, ccy))}</b>`, "Mở các khoản thu của nhóm này ở tab mới")).join("")}
            </div>
          </div>
        </article>
      </div>
      <div class="rpt-split">
        <article class="card" style="padding: 0">
          <div class="card-head" style="padding: 16px 16px 8px">
            <div><h3 class="section-title">Sản phẩm Bán chạy</h3><p class="muted">Danh sách các mặt hàng đóng góp doanh thu lớn nhất</p></div>
          </div>
          <div class="table-wrap">
            <table class="rpt-table">
              <thead><tr><th>Tên sản phẩm</th><th class="amount">SL</th><th class="amount">Doanh thu</th><th>Mã đơn</th></tr></thead>
              <tbody>
                ${topRows.map((p) => `<tr><td><a class="rpt-row-link" href="#/incomes?view=${p.id}" target="_blank" rel="noopener" title="Mở khoản thu này ở tab mới" translate="no">${esc(p.description)}</a></td><td class="amount muted">${esc(p.productQty || "—")}</td><td class="amount">${esc(money(p.amount, ccy, p.incomeDate))}</td><td class="amount muted" translate="no">${esc(p.orderCode || "—")}</td></tr>`).join("")}
              </tbody>
            </table>
          </div>
        </article>
        <article class="card">
          <h3 class="section-title">Cơ cấu Chi phí</h3>
          <p class="muted" style="margin-bottom: 12px">Tỷ trọng chi phí theo loại chi · theo bộ lọc đang chọn · ${ccy}</p>
          ${expCats.length === 0
            ? '<div class="empty" style="padding: 32px 0">Không có khoản chi trong bộ lọc đang chọn.</div>'
            : `<div class="donut-row">
                <div class="chart-donut"><canvas id="rpt-exp-pie"></canvas></div>
                <div class="donut-legend-side">
                  ${expCats.map((d, i) => this.drillTag(catHref("EXPENSE", d.name), "rpt-legend-row", `
                    <span><i class="swatch" style="background: ${colors[i % colors.length]}"></i><span translate="no">${esc(d.name)}</span></span><b>${tex ? Math.round((d.amount / tex) * 100) : 0}% · ${esc(fmtCcy(d.amount, ccy))}</b>`, "Mở các khoản chi của loại này ở tab mới")).join("")}
                </div>
              </div>`}
        </article>
      </div>`;

    const keep = [".gm2-detail", ".gm2-groups"].map((sel) => [sel, root.querySelector(sel)?.scrollTop || 0]);
    const pageY = window.scrollY;
    root.innerHTML = filterbar + content + this.groupsModalHtml() + this.xlsModalHtml();
    keep.forEach(([sel, top]) => { const el = root.querySelector(sel); if (el) el.scrollTop = top; });
    const panel = root.querySelector(".rpt-pick-panel");
    if (panel) {
      const over = panel.getBoundingClientRect().right - (document.documentElement.clientWidth - 16);
      if (over > 0) panel.style.left = `${-over}px`;
    }
    window.scrollTo(0, pageY);

    bindRoot(root, {
      click: (e) => {
        if (e.target.classList.contains("modal-back")) { s.groupsOpen = false; s.xlsOpen = false; this.render(root); return; }
        const el = e.target.closest("[data-action]");
        if (s.pickOpen && !e.target.closest(".rpt-pick-wrap")) {
          s.pickOpen = false;
          if (!el) { this.render(root); return; }
        }
        if (!el) return;
        const a = el.dataset.action;
        if (a === "export") { this.exportReport(el); return; }
        if (a === "xls-range") { this.setXlsRange(root, el.dataset.range); return; }
        if (a === "xls-cols") {
          const defs = el.dataset.sheet === "inc" ? EXCEL_INCOME_COLS : EXCEL_EXPENSE_COLS;
          const on = el.dataset.mode === "all" ? defs.map((c) => c.key) : el.dataset.mode === "default" ? excelDefaultCols(defs) : [];
          root.querySelectorAll(`[data-xls-sec="${el.dataset.sheet}"] input[type="checkbox"]`).forEach((cb) => { cb.checked = on.includes(cb.value); });
          return;
        }
        if (a === "group-del") { this.deleteGroup(Number(el.dataset.id)); return; }
        if (a === "gm-all") { this.setGroupKind(el.dataset.kind, el.dataset.on === "1"); return; }
        if (a === "group-pick") s.groupSel = Number(el.dataset.id);
        if (a === "pick-save") { this.saveSelectionAsGroup(root); return; }
        if (a === "pick-clear" || a === "pick-all") {
          if (a === "pick-clear") s.sel = [];
          else {
            const ids = (el.dataset.kind === "INCOME" ? INCOME_CATEGORIES : EXPENSE_CATEGORIES).map((c) => c.id);
            const all = ids.every((id) => s.sel.includes(id));
            s.sel = all ? s.sel.filter((id) => !ids.includes(id)) : [...new Set([...s.sel, ...ids])];
          }
          s.group = "";
          this.refreshPick(root);
          return;
        }
        if (a === "set") { s[el.dataset.key] = el.dataset.value; if (el.dataset.key === "kind") s.pickOpen = false; }
        else if (a === "pick-toggle") s.pickOpen = !s.pickOpen;
        else if (a === "pick-close") s.pickOpen = false;
        else if (a === "groups-open") s.groupsOpen = true;
        else if (a === "groups-close") s.groupsOpen = false;
        else if (a === "xls-open") { s.xlsOpen = true; s.pickOpen = false; }
        else if (a === "xls-close") s.xlsOpen = false;
        this.render(root);
      },
      change: (e) => {
        const t = e.target;
        if ((t.name === "from" || t.name === "to") && t.closest(".xls-modal")) { this.markXlsRange(root); return; }
        if (t.dataset.pick) {
          const id = Number(t.dataset.pick);
          s.sel = t.checked ? [...new Set([...s.sel, id])] : s.sel.filter((x) => x !== id);
          s.group = "";
          this.refreshPick(root);
          return;
        }
        if ((t.name === "sheet" || t.name === "group") && t.closest(".xls-modal")) { this.xlsSyncSections(root); return; }
        if (t.dataset.gmGroup) { this.toggleGroupCat(Number(t.dataset.gmGroup), Number(t.dataset.gmCat), t.checked); return; }
        if (t.dataset.groupName) {
          const name = t.value.trim();
          if (name) updateGroup(Number(t.dataset.groupName), { name }).then((ok) => ok && toast(`Đã đổi tên nhóm thành "${name}"`));
          return;
        }
        const { field } = t.dataset;
        const v = t.value;
        if (!field) return;
        if (field === "ccy") { setCcy(v); return; }
        if (field === "group") {
          const g = CATEGORY_GROUPS.find((x) => String(x.id) === v);
          s.group = g ? v : "";
          s.sel = g ? [...g.categoryIds] : [];
          this.render(root);
          return;
        }
        if (field === "from") s.range = { from: v, to };
        else if (field === "to") s.range = { from, to: v };
        else if (field === "kind") s.kind = v;
        else s[field] = v;
        this.render(root);
      },
      input: (e) => {
        const t = e.target;
        if (t.dataset.gq === undefined && t.dataset.cq === undefined) return;
        const q = t.value.trim().toLowerCase();
        const items = root.querySelectorAll(t.dataset.gq !== undefined ? ".gm2-group" : ".gm-cat-chip");
        items.forEach((el) => { (el.closest("li") || el).hidden = Boolean(q) && !el.dataset.name.includes(q); });
      },
      submit: async (e) => {
        if (e.target.dataset.form === "xls") { e.preventDefault(); this.exportCustom(root, e.target, e.submitter); return; }
        if (e.target.dataset.form !== "group-add") return;
        e.preventDefault();
        const name = e.target.elements.name.value.trim();
        const res = name ? await addGroup(name, []) : null;
        if (res?.id) {
          this.state.groupSel = Number(res.id);
          toast(`Đã thêm nhóm "${name}"`);
          this.render(root);
        }
      },
    });

    // ---- Biểu đồ
    const animate = !this.calm;
    this.calm = true;
    if (typeof Chart === "undefined") return;
    const doughnut = (el, rows, cutout) => {
      if (!el || !rows.length) return;
      this.charts.push(new Chart(el, {
        type: "doughnut",
        data: { labels: rows.map((x) => x.name), datasets: [{ data: rows.map((x) => x.amount), backgroundColor: rows.map((_, i) => colors[i % colors.length]), borderWidth: 0 }] },
        options: { plugins: { legend: { display: false } }, cutout, maintainAspectRatio: false, ...(animate ? {} : { animation: false }) },
      }));
    };
    const conv = (v) => round2(v);
    this.charts.push(new Chart(root.querySelector("#rpt-trend"), {
      type: "line",
      data: {
        labels: monthly.length ? monthly.map((x) => x.m) : ["Không có dữ liệu"],
        datasets: [
          { label: "Doanh thu", data: monthly.map((x) => conv(x.income)), borderColor: CHART_INCOME, backgroundColor: "rgba(0,113,227,0.12)", fill: true, tension: 0.35, pointRadius: 3, pointBackgroundColor: CHART_INCOME, borderWidth: 2 },
          { label: "Chi phí", data: monthly.map((x) => conv(x.expense)), borderColor: CHART_EXPENSE, backgroundColor: "transparent", fill: false, tension: 0.35, pointRadius: 3, pointBackgroundColor: CHART_EXPENSE, borderWidth: 2 },
        ],
      },
      options: { plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true, grid: { color: "#EEF1F4" } }, x: { grid: { display: false } } }, maintainAspectRatio: false, ...(animate ? {} : { animation: false }) },
    }));
    doughnut(root.querySelector("#rpt-pie"), incCats, "62%");
    doughnut(root.querySelector("#rpt-exp-pie"), expCats, "62%");
  },
};
