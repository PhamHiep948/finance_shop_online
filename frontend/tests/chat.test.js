// Test trợ lý hỏi đáp: cắt hội thoại cho vừa giới hạn gửi lên, đổi câu trả lời thành HTML an toàn.
const test = require("node:test");
const assert = require("node:assert/strict");
const { loadScripts } = require("./load");

const { chat, chatMessagesHtml, chatTrimHistory, chatFormat, chatSettingsHtml, chatSettingsRequest, CHAT_MAX_MESSAGES } =
  loadScripts(["js/format.js", "js/chat.js"])(
    ["chat", "chatMessagesHtml", "chatTrimHistory", "chatFormat", "chatSettingsHtml", "chatSettingsRequest", "CHAT_MAX_MESSAGES"],
  );

/** Hội thoại xen kẽ hỏi / đáp gồm `n` tin, bắt đầu bằng câu hỏi. */
const conversation = (n) => Array.from({ length: n }, (_, i) => ({ role: i % 2 ? "assistant" : "user", content: `Tin ${i + 1}` }));

test("hội thoại ngắn giữ nguyên", () => {
  const messages = conversation(3);
  assert.equal(JSON.stringify(chatTrimHistory(messages)), JSON.stringify(messages));
});

test("hội thoại dài chỉ gửi các tin mới nhất và luôn bắt đầu bằng câu hỏi", () => {
  const messages = conversation(CHAT_MAX_MESSAGES + 5);
  const sent = chatTrimHistory(messages);
  assert.ok(sent.length <= CHAT_MAX_MESSAGES);
  assert.equal(sent[0].role, "user");
  assert.equal(JSON.stringify(sent.at(-1)), JSON.stringify(messages.at(-1)));
});

test("chỉ gửi vai và nội dung, không gửi tên AI đã trả lời", () => {
  const sent = chatTrimHistory([
    { role: "user", content: "Hỏi" },
    { role: "assistant", content: "Đáp", provider: "Gemini" },
    { role: "user", content: "Hỏi tiếp" },
  ]);
  assert.equal(JSON.stringify(sent), JSON.stringify([
    { role: "user", content: "Hỏi" },
    { role: "assistant", content: "Đáp" },
    { role: "user", content: "Hỏi tiếp" },
  ]));
});

test("không có câu hỏi nào thì không gửi gì", () => {
  assert.equal(chatTrimHistory([{ role: "assistant", content: "Chào" }]).length, 0);
});

test("câu trả lời được escape, chỉ đổi **đậm**", () => {
  assert.equal(chatFormat("Lãi **120 USD** <b>x</b>"), "Lãi <strong>120 USD</strong> &lt;b&gt;x&lt;/b&gt;");
  assert.equal(chatFormat('<img src=x onerror="alert(1)">'), "&lt;img src=x onerror=&quot;alert(1)&quot;&gt;");
});

test("lỗi ngay câu hỏi đầu tiên vẫn hiện câu báo lỗi dưới lời chào", () => {
  Object.assign(chat, { messages: [], busy: false, error: "Chưa cấu hình Claude API key." });
  const html = chatMessagesHtml();
  assert.match(html, /class="chat-empty"/);
  assert.match(html, /class="chat-msg is-error"/);
  assert.match(html, /Chưa cấu hình Claude API key\./);
});

test("tin nhắn hội thoại gắn translate=\"no\" và escape nội dung", () => {
  Object.assign(chat, { messages: [{ role: "user", content: "<b>Hỏi</b>" }, { role: "assistant", content: "**Đáp**", provider: "Gemini" }], busy: false, error: "" });
  const html = chatMessagesHtml();
  assert.doesNotMatch(html, /chat-empty/);
  assert.match(html, /is-user" translate="no">&lt;b&gt;Hỏi&lt;\/b&gt;</);
  assert.match(html, /is-bot" translate="no"><strong>Đáp<\/strong><span class="chat-by">Gemini<\/span>/);
});

/** Cài đặt AI mẫu như backend trả về (key đã che). */
const aiSettings = () => ({
  order: ["Gemini", "Claude", "OpenAI"],
  providers: [
    { name: "Gemini", hasKey: true, keyHint: "••••9876", model: "gemini-flash-latest", baseUrl: "" },
    { name: "Claude", hasKey: false, keyHint: "", model: "claude-opus-5-5", baseUrl: "" },
    { name: "OpenAI", hasKey: false, keyHint: "", model: "", baseUrl: "https://api.openai.com/v1" },
  ],
});

test("cài đặt AI: ô key là ô mật khẩu để trống, chỉ hiện key đã che", () => {
  Object.assign(chat, { settings: null, settingsError: "", settingsNote: "", settingsBusy: false });
  assert.match(chatSettingsHtml(), /Đang tải/);

  chat.settings = aiSettings();
  const html = chatSettingsHtml();
  assert.equal((html.match(/type="password" name="apiKey"/g) || []).length, 3);
  assert.doesNotMatch(html, /name="apiKey"[^>]*value=/);
  assert.match(html, /Đã có key <span translate="no">••••9876<\/span>/);
  assert.equal((html.match(/name="clearKey"/g) || []).length, 1);
  assert.equal((html.match(/name="baseUrl"/g) || []).length, 1);
});

test("lưu cài đặt AI: AI chọn hỏi trước đứng đầu, key bỏ trống gửi rỗng, chỉ OpenAI gửi địa chỉ API", () => {
  const body = chatSettingsRequest(aiSettings(), {
    first: "Claude",
    providers: {
      Gemini: { apiKey: "", clearKey: false, model: " gemini-pro-latest " },
      Claude: { apiKey: "  sk-ant-new  ", clearKey: false, model: "claude-opus-5-5" },
      OpenAI: { apiKey: "", clearKey: false, model: "", baseUrl: " https://api.deepseek.com/v1 " },
    },
  });
  assert.equal(JSON.stringify(body.order), JSON.stringify(["Claude", "Gemini", "OpenAI"]));
  assert.equal(JSON.stringify(body.providers), JSON.stringify([
    { name: "Gemini", apiKey: "", clearKey: false, model: "gemini-pro-latest" },
    { name: "Claude", apiKey: "sk-ant-new", clearKey: false, model: "claude-opus-5-5" },
    { name: "OpenAI", apiKey: "", clearKey: false, model: "", baseUrl: "https://api.deepseek.com/v1" },
  ]));
});
