// Trợ lý hỏi đáp (AI: Claude, Gemini, OpenAI…): nút tròn ở góc dưới phải mở khung chat; gửi cả hội thoại lên /api/v1/chat
// và hiện câu trả lời kèm tên AI đã trả lời.
// Hội thoại nhớ trong sessionStorage nên chuyển trang / tải lại trang vẫn còn, đóng tab thì mất.
// Nút bánh răng mở phần Cài đặt AI để nhập / đổi API key ngay trên trang (/api/v1/ai-settings); key đã lưu chỉ hiện 4 ký tự cuối.

/** Số tin nhắn tối đa gửi lên mỗi lần (khớp giới hạn của backend). */
const CHAT_MAX_MESSAGES = 40;
/** Số ký tự tối đa của một câu hỏi (khớp giới hạn của backend). */
const CHAT_MAX_LENGTH = 4000;
/** Khóa lưu hội thoại trong sessionStorage. */
const CHAT_STORAGE_KEY = "fm_chat";
/** Câu hỏi gợi ý khi chưa có tin nhắn nào. */
const CHAT_SUGGESTIONS = [
  "Bạn giúp được gì cho tôi?",
  "Xem lãi tháng này ở đâu?",
  "Tỷ giá EUR dùng để làm gì?",
];

/** Gợi ý lấy key / điền ô cho từng nhà cung cấp AI trong phần Cài đặt AI. */
const CHAT_PROVIDER_HINTS = {
  Claude: "Key dạng sk-ant-…, lấy ở platform.claude.com → API Keys (nạp tiền ở Billing).",
  Gemini: "Lấy key ở aistudio.google.com → Get API key.",
  OpenAI: "Dùng cho OpenAI, DeepSeek, Groq, OpenRouter…: điền đủ key, model và địa chỉ API của dịch vụ đó.",
};

/**
 * Trạng thái khung chat: open = đang mở; busy = đang chờ trả lời; messages = hội thoại; error = câu báo lỗi lần gửi cuối;
 * view = "chat" hoặc "settings" (phần Cài đặt AI); settings = cài đặt AI đọc từ backend (key đã che); settingsBusy = đang
 * tải / lưu; settingsError, settingsNote = câu báo lỗi / câu báo đã lưu của phần cài đặt.
 */
const chat = {
  open: false, busy: false, messages: [], error: "", panel: null, fab: null,
  view: "chat", settings: null, settingsBusy: false, settingsError: "", settingsNote: "",
};

/**
 * Cắt hội thoại cho vừa giới hạn gửi lên: giữ các tin mới nhất (tối đa `max`), bỏ các tin đầu không phải của người dùng
 * (backend yêu cầu tin đầu là câu hỏi) và chỉ giữ vai + nội dung (tên AI đã trả lời chỉ để hiện, không gửi lên).
 */
function chatTrimHistory(messages, max = CHAT_MAX_MESSAGES) {
  const recent = messages.slice(-max);
  const start = recent.findIndex((m) => m.role === "user");
  return start < 0 ? [] : recent.slice(start).map(({ role, content }) => ({ role, content }));
}

/**
 * Đổi câu trả lời (chữ thường, có thể có **đậm** và dòng gạch đầu dòng kiểu Markdown) thành HTML an toàn: escape trước,
 * rồi chỉ đổi **…** thành chữ đậm; xuống dòng giữ nguyên nhờ CSS white-space: pre-wrap.
 */
function chatFormat(text) {
  return esc(text).replace(/\*\*([^*\n]+)\*\*/g, "<strong>$1</strong>");
}

/** Đọc hội thoại đã lưu trong sessionStorage (dữ liệu hỏng thì bỏ). */
function chatLoad() {
  try {
    const saved = JSON.parse(sessionStorage.getItem(CHAT_STORAGE_KEY) || "[]");
    chat.messages = Array.isArray(saved)
      ? saved.filter((m) => m && (m.role === "user" || m.role === "assistant") && typeof m.content === "string")
      : [];
  } catch {
    chat.messages = [];
  }
}

/** Lưu hội thoại vào sessionStorage. */
function chatSave() {
  sessionStorage.setItem(CHAT_STORAGE_KEY, JSON.stringify(chat.messages));
}

/**
 * HTML danh sách tin nhắn: chưa có tin thì hiện lời chào và câu hỏi gợi ý; đang chờ thì thêm dòng "Đang trả lời…"; lần
 * gửi cuối bị lỗi thì thêm câu báo lỗi ở cuối (kể cả khi chưa có tin nào, ví dụ lỗi ngay câu hỏi đầu tiên).
 */
function chatMessagesHtml() {
  const items = [];
  if (!chat.messages.length && !chat.busy) {
    items.push(`
      <div class="chat-empty">
        <p>Xin chào! Tôi là trợ lý của Mina Store. Hãy hỏi tôi về cách dùng phần mềm.</p>
        <p class="chat-note">Hiện trợ lý chưa đọc được số liệu của shop.</p>
        <div class="chat-suggestions">
          ${CHAT_SUGGESTIONS.map((q) => `<button type="button" class="chat-suggestion" data-q="${esc(q)}">${esc(q)}</button>`).join("")}
        </div>
      </div>`);
  }
  items.push(...chat.messages.map((m) => m.role === "user"
    ? `<div class="chat-msg is-user" translate="no">${esc(m.content)}</div>`
    : `<div class="chat-msg is-bot" translate="no">${chatFormat(m.content)}${m.provider ? `<span class="chat-by">${esc(m.provider)}</span>` : ""}</div>`));
  if (chat.busy) items.push(`<div class="chat-msg is-bot is-typing">Đang trả lời…</div>`);
  if (chat.error) {
    items.push(`<div class="chat-msg is-error">${icon("triangle-alert", 14)} <span>${esc(chat.error)}
      <button type="button" class="chat-link chat-open-settings">Mở Cài đặt AI</button></span></div>`);
  }
  return items.join("");
}

/**
 * HTML phần Cài đặt AI: chọn AI hỏi trước, rồi mỗi nhà cung cấp một khung gồm trạng thái key (đã che, chỉ 4 ký tự cuối),
 * ô dán key mới (ô mật khẩu, bỏ trống = giữ key cũ), ô xóa key (khi đã có key), ô model, và ô địa chỉ API (chỉ OpenAI).
 * Chưa tải xong thì hiện "Đang tải…"; tải lỗi thì chỉ hiện câu báo lỗi.
 */
function chatSettingsHtml() {
  const head = `<p class="chat-note">Key lưu trên máy chạy backend; trang web chỉ hiện 4 ký tự cuối. Chỉ cần một AI có key là dùng được,
    AI đầu tiên lỗi (hết tiền, key sai…) thì tự chuyển AI sau.</p>`;
  const error = chat.settingsError
    ? `<div class="chat-msg is-error">${icon("triangle-alert", 14)} <span>${esc(chat.settingsError)}</span></div>` : "";
  const s = chat.settings;
  if (!s) return `${head}${error}${chat.settingsError ? "" : `<p class="chat-note">Đang tải…</p>`}`;

  const providers = s.providers.map((p) => `
    <fieldset class="chat-provider" data-name="${esc(p.name)}">
      <legend translate="no">${esc(p.name)}</legend>
      <div class="chat-key-state ${p.hasKey ? "has-key" : ""}">
        ${p.hasKey ? `${icon("circle-check", 14)} <span>Đã có key <span translate="no">${esc(p.keyHint)}</span></span>` : "Chưa có key"}
      </div>
      <label class="chat-field">
        <span>${p.hasKey ? "Đổi key mới" : "API key"}</span>
        <input type="password" name="apiKey" autocomplete="new-password" spellcheck="false"
          placeholder="${p.hasKey ? "Bỏ trống để giữ key cũ" : "Dán key vào đây"}">
      </label>
      ${p.hasKey ? `<label class="chat-check"><input type="checkbox" name="clearKey"> Xóa key này</label>` : ""}
      <label class="chat-field">
        <span>Model</span>
        <input type="text" name="model" value="${esc(p.model)}" spellcheck="false" translate="no">
      </label>
      ${p.name === "OpenAI" ? `
      <label class="chat-field">
        <span>Địa chỉ API</span>
        <input type="text" name="baseUrl" value="${esc(p.baseUrl)}" spellcheck="false" translate="no" placeholder="https://api.openai.com/v1">
      </label>` : ""}
      <p class="chat-hint">${esc(CHAT_PROVIDER_HINTS[p.name] || "")}</p>
    </fieldset>`).join("");

  return `${head}
    <label class="chat-field">
      <span>Hỏi AI nào trước</span>
      <select name="first" translate="no">
        ${s.order.map((n) => `<option value="${esc(n)}">${esc(n)}</option>`).join("")}
      </select>
    </label>
    ${providers}
    ${error}
    ${chat.settingsNote ? `<div class="chat-saved">${icon("check", 14)} <span>${esc(chat.settingsNote)}</span></div>` : ""}
    <div class="chat-settings-actions">
      <button type="button" class="btn secondary sm chat-settings-back">Quay lại</button>
      <button type="submit" class="btn primary sm chat-settings-save" ${chat.settingsBusy ? "disabled" : ""}>
        ${chat.settingsBusy ? "Đang lưu…" : "Lưu"}</button>
    </div>`;
}

/**
 * Dữ liệu gửi lên khi lưu Cài đặt AI. `values` = { first, providers: { Tên: { apiKey, clearKey, model, baseUrl } } } đọc
 * từ form. Thứ tự: AI chọn hỏi trước đứng đầu, các AI khác giữ thứ tự cũ. Ô key bỏ trống gửi chuỗi rỗng (backend giữ key
 * cũ); địa chỉ API chỉ gửi khi form có ô đó (OpenAI) để không xóa địa chỉ của nhà khác.
 */
function chatSettingsRequest(settings, values) {
  const first = settings.order.includes(values.first) ? values.first : settings.order[0];
  return {
    order: [first, ...settings.order.filter((n) => n !== first)],
    providers: settings.providers.map((p) => {
      const v = values.providers?.[p.name] || {};
      const item = { name: p.name, apiKey: String(v.apiKey ?? "").trim(), clearKey: !!v.clearKey, model: String(v.model ?? p.model).trim() };
      if (v.baseUrl !== undefined) item.baseUrl = String(v.baseUrl).trim();
      return item;
    }),
  };
}

/** Đọc các ô của form Cài đặt AI thành `values` cho chatSettingsRequest. */
function chatReadSettingsForm(form) {
  const providers = {};
  form.querySelectorAll(".chat-provider").forEach((box) => {
    const field = (name) => box.querySelector(`[name="${name}"]`);
    providers[box.dataset.name] = {
      apiKey: field("apiKey")?.value,
      clearKey: field("clearKey")?.checked,
      model: field("model")?.value,
      baseUrl: field("baseUrl") ? field("baseUrl").value : undefined,
    };
  });
  return { first: form.querySelector('[name="first"]')?.value, providers };
}

/** Vẽ lại phần Cài đặt AI (giữ AI đang chọn hỏi trước = AI đầu tiên trong thứ tự đã lưu). */
function chatRenderSettings() {
  const form = chat.panel.querySelector(".chat-settings");
  form.innerHTML = chatSettingsHtml();
  const first = form.querySelector('[name="first"]');
  if (first && chat.settings) first.value = chat.settings.order[0];
}

/** Chuyển khung chat sang phần Cài đặt AI hoặc quay lại hội thoại. */
function chatSetView(view) {
  chat.view = view;
  chat.panel.classList.toggle("is-settings", view === "settings");
  chat.panel.querySelector(".chat-settings-btn").classList.toggle("is-active", view === "settings");
}

/** Mở phần Cài đặt AI và tải cài đặt hiện có từ backend (key đã che). */
async function chatOpenSettings() {
  Object.assign(chat, { settings: null, settingsError: "", settingsNote: "", settingsBusy: false });
  chatSetView("settings");
  chatRenderSettings();
  try {
    chat.settings = await api("/ai-settings");
  } catch (e) {
    chat.settingsError = e.status === 404 ? "Backend chưa có chức năng cài đặt AI: hãy tắt backend rồi chạy lại bản mới." : e.message;
  }
  chatRenderSettings();
}

/** Đóng phần Cài đặt AI, quay lại hội thoại (lỗi cũ có thể do thiếu key nên xóa đi để hỏi lại). */
function chatCloseSettings() {
  chatSetView("chat");
  chat.error = "";
  chatRender();
  chat.panel.querySelector(".chat-input").focus();
}

/**
 * Lưu Cài đặt AI: gửi lên backend, nhận lại cài đặt mới (key đã che) rồi vẽ lại, nên ô key được xóa trống và chỉ còn
 * hiện 4 ký tự cuối; cuộn tới câu báo đã lưu. Lỗi thì giữ nguyên chữ trong các ô để sửa và lưu lại, chỉ thay câu báo.
 */
async function chatSaveSettings() {
  if (!chat.settings || chat.settingsBusy) return;
  const form = chat.panel.querySelector(".chat-settings");
  const body = chatSettingsRequest(chat.settings, chatReadSettingsForm(form));
  chat.settingsBusy = true;
  chat.settingsError = "";
  chat.settingsNote = "";
  const save = form.querySelector(".chat-settings-save");
  save.disabled = true;
  save.textContent = "Đang lưu…";
  try {
    chat.settings = await api("/ai-settings", { method: "PUT", body });
    chat.settingsNote = "Đã lưu. Trợ lý dùng cài đặt mới ngay, không cần khởi động lại.";
    chat.settingsBusy = false;
    chatRenderSettings();
    form.querySelector(".chat-saved")?.scrollIntoView({ block: "nearest" });
  } catch (e) {
    chat.settingsBusy = false;
    chat.settingsError = e.message;
    save.disabled = false;
    save.textContent = "Lưu";
    form.querySelectorAll(".chat-msg.is-error, .chat-saved").forEach((el) => el.remove());
    form.querySelector(".chat-settings-actions").insertAdjacentHTML("beforebegin",
      `<div class="chat-msg is-error">${icon("triangle-alert", 14)} <span>${esc(chat.settingsError)}</span></div>`);
  }
}

/** Vẽ lại danh sách tin nhắn, trạng thái nút gửi, rồi cuộn xuống tin mới nhất. */
function chatRender() {
  if (!chat.panel) return;
  const list = chat.panel.querySelector(".chat-messages");
  list.innerHTML = chatMessagesHtml();
  list.scrollTop = list.scrollHeight;
  chat.panel.querySelector(".chat-send").disabled = chat.busy;
  chat.panel.querySelector(".chat-new").disabled = chat.busy || (!chat.messages.length && !chat.error);
}

/** Mở / đóng khung chat; mở thì đặt con trỏ vào ô nhập. */
function chatToggle(open = !chat.open) {
  chat.open = open;
  chat.panel.classList.toggle("is-open", open);
  chat.fab.classList.toggle("is-open", open);
  chat.fab.innerHTML = open ? icon("x", 22) : icon("message-circle", 22);
  chat.fab.title = open ? "Đóng trợ lý" : "Trợ lý hỏi đáp";
  if (open) {
    chatRender();
    chat.panel.querySelector(".chat-input").focus();
  }
}

/**
 * Gửi câu hỏi: thêm vào hội thoại, gửi cả hội thoại (đã cắt cho vừa giới hạn) lên backend, nhận câu trả lời thì thêm
 * vào và lưu. Lỗi thì bỏ câu hỏi khỏi hội thoại, trả chữ lại ô nhập để gửi lại và hiện câu báo lỗi.
 */
async function chatSend(text) {
  const question = String(text ?? "").trim();
  if (!question || chat.busy) return;
  if (question.length > CHAT_MAX_LENGTH) {
    chat.error = `Câu hỏi dài quá ${CHAT_MAX_LENGTH} ký tự.`;
    chatRender();
    return;
  }
  const input = chat.panel.querySelector(".chat-input");
  input.value = "";
  chat.error = "";
  chat.messages.push({ role: "user", content: question });
  chat.busy = true;
  chatRender();
  try {
    const res = await api("/chat", { method: "POST", body: { messages: chatTrimHistory(chat.messages) } });
    chat.messages.push({ role: "assistant", content: res?.reply || "(Không có câu trả lời)", provider: res?.provider || "" });
    chatSave();
  } catch (e) {
    chat.messages.pop();
    chat.error = e.status === 404 ? "Backend chưa có chức năng trợ lý: hãy tắt backend rồi chạy lại bản mới." : e.message;
    if (!input.value) input.value = question;
  } finally {
    chat.busy = false;
    chatRender();
    input.focus();
  }
}

/** Xóa hội thoại để bắt đầu cuộc trò chuyện mới. */
function chatReset() {
  chat.messages = [];
  chat.error = "";
  chatSave();
  chatRender();
  chat.panel.querySelector(".chat-input").focus();
}

/**
 * Tạo nút tròn và khung chat (gắn ngoài #root để không mất khi trang vẽ lại), nạp hội thoại đã lưu và gắn sự kiện:
 * Enter để gửi, Shift + Enter để xuống dòng, Esc để đóng, bấm câu gợi ý để hỏi ngay, nút bánh răng / "Mở Cài đặt AI"
 * để mở phần Cài đặt AI, trong đó Lưu để lưu và Quay lại để về hội thoại.
 */
function initChat() {
  chatLoad();
  chat.fab = document.createElement("button");
  chat.fab.type = "button";
  chat.fab.className = "chat-fab";
  chat.fab.setAttribute("aria-label", "Trợ lý hỏi đáp");
  chat.fab.addEventListener("click", () => chatToggle());

  chat.panel = document.createElement("section");
  chat.panel.className = "chat-panel";
  chat.panel.setAttribute("aria-label", "Trợ lý hỏi đáp");
  chat.panel.innerHTML = `
    <header class="chat-head">
      <div class="chat-title">${icon("message-circle", 18)} <span>Trợ lý hỏi đáp</span></div>
      <button type="button" class="chat-icon-btn chat-settings-btn" title="Cài đặt AI (API key)">${icon("settings", 16)}</button>
      <button type="button" class="chat-icon-btn chat-new" title="Cuộc trò chuyện mới">${icon("rotate-ccw", 16)}</button>
      <button type="button" class="chat-icon-btn chat-close" title="Đóng">${icon("x", 16)}</button>
    </header>
    <div class="chat-messages" aria-live="polite"></div>
    <form class="chat-settings" autocomplete="off"></form>
    <form class="chat-form">
      <textarea class="chat-input" rows="2" maxlength="${CHAT_MAX_LENGTH}" placeholder="Nhập câu hỏi… (Enter để gửi, Shift + Enter để xuống dòng)"></textarea>
      <button type="submit" class="chat-send" title="Gửi">${icon("send", 18)}</button>
    </form>`;

  const input = chat.panel.querySelector(".chat-input");
  chat.panel.querySelector(".chat-form").addEventListener("submit", (e) => {
    e.preventDefault();
    chatSend(input.value);
  });
  input.addEventListener("keydown", (e) => {
    if (e.key === "Enter" && !e.shiftKey && !e.isComposing) {
      e.preventDefault();
      chatSend(input.value);
    }
  });
  chat.panel.addEventListener("keydown", (e) => {
    if (e.key === "Escape") chatToggle(false);
  });
  chat.panel.querySelector(".chat-close").addEventListener("click", () => chatToggle(false));
  chat.panel.querySelector(".chat-new").addEventListener("click", chatReset);
  chat.panel.querySelector(".chat-messages").addEventListener("click", (e) => {
    const btn = e.target.closest(".chat-suggestion");
    if (btn) chatSend(btn.dataset.q);
    if (e.target.closest(".chat-open-settings")) chatOpenSettings();
  });
  chat.panel.querySelector(".chat-settings-btn").addEventListener("click", () => {
    if (chat.view === "settings") chatCloseSettings();
    else chatOpenSettings();
  });
  const settingsForm = chat.panel.querySelector(".chat-settings");
  settingsForm.addEventListener("submit", (e) => {
    e.preventDefault();
    chatSaveSettings();
  });
  settingsForm.addEventListener("click", (e) => {
    if (e.target.closest(".chat-settings-back")) chatCloseSettings();
  });

  document.body.append(chat.panel, chat.fab);
  chatToggle(false);
}
