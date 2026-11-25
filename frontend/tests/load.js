// Nạp các file JS của trang (script thường, không phải module) vào một môi trường riêng để test bằng `node --test`.
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

/**
 * Chạy các file `files` trong một môi trường giả (console, Intl, hẹn giờ, localStorage giả và các biến thêm
 * `extraGlobals`), trả về hàm nhận danh sách tên cần lấy ra. `const` / `let` ở cấp cao nhất không thành thuộc tính
 * của môi trường, nên chạy kèm một biểu thức trả ra các tên cần dùng.
 */
function loadScripts(files, extraGlobals = {}) {
  const ctx = vm.createContext({
    console, Intl, setTimeout, clearTimeout,
    localStorage: { getItem: () => null, setItem() {}, removeItem() {} },
    icon: () => "",
    ...extraGlobals,
  });
  const source = files.map((f) => fs.readFileSync(path.join(__dirname, "..", f), "utf8")).join("\n;\n");
  return (names) => vm.runInContext(`${source}\n;({ ${names.join(", ")} })`, ctx);
}

module.exports = { loadScripts };
