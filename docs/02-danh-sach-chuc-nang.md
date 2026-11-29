# Danh sách chức năng

| ID | Chức năng | Màn hình | Trạng thái |
|---|---|---|---|
| F01 | Tổng quan (dashboard) | `#/dashboard` | Có |
| F02 | Quản lý khoản thu | `#/incomes` | Có |
| F03 | Quản lý khoản chi | `#/expenses` | Có |
| F04 | Tiền xưởng / tiền ship gắn với khoản thu | panel chi tiết khoản thu | Có |
| F05 | Chứng từ đính kèm | panel chi tiết | Có |
| F06 | Loại thu / loại chi / phạm vi khoản chi | hộp "Loại thu", "Loại chi", "Phạm vi" | Có |
| F07 | Đồng bộ đơn Etsy (tay + tự động) | hộp "Đồng bộ Etsy" | Có |
| F08 | Tỷ giá EUR → USD theo tháng | `#/fx` | Có |
| F09 | Báo cáo + nhóm loại + xuất Excel / PDF | `#/reports` | Có |
| F10 | Lịch sử chỉnh sửa | `#/history` | Có |
| F11 | Thùng rác (30 ngày) | `#/trash` | Có |
| F12 | Khóa sổ theo quý / tháng | toàn ứng dụng | Có |
| F13 | Trợ lý hỏi đáp (AI: Claude / Gemini / OpenAI) | nút tròn góc dưới phải (mọi trang) | Đang làm (chưa đọc dữ liệu) |

## F01 Tổng quan

Doanh thu, chi phí, lợi nhuận và số giao dịch trong 7 ngày qua; biểu đồ xu hướng; doanh thu theo kênh; sản phẩm bán chạy; phân bổ ngoại tệ.

## F02 / F03 Khoản thu, khoản chi

- Bảng nhiều cột, **chọn cột hiển thị** và thứ tự cột (lưu trên trình duyệt).
- 3 ô tổng **theo đúng bộ lọc đang chọn**: số đơn / số khoản, tổng trước thuế, tổng sau thuế.
- Bộ lọc: thời gian (gõ `dd/mm/yyyy` hoặc chọn lịch), **chọn nhiều nhóm sản phẩm / loại chi cùng lúc** (tick từng loại hoặc tick cả một nhóm loại đã lưu — dùng chung với trang Báo cáo; lưu được các loại đang tick thành nhóm mới ngay trong bộ lọc), nguồn (nhập tay / Etsy / từ khoản thu), khu vực (trong / ngoài EU) hoặc phạm vi.
- Mở từ trang Báo cáo (tab mới) thì nhận sẵn bộ lọc qua địa chỉ: `#/incomes?from=yyyy-mm-dd&to=yyyy-mm-dd&cats=1,23&src=ETSY` (`cats=none` = chưa phân nhóm; còn có `region`, `origin`, `q`).
- Tìm kiếm: tên sản phẩm, mã đơn, **ID hóa đơn tiền xưởng / ship** (khoản thu); nội dung, bên nhận, ID hóa đơn, mã đơn (khoản chi).
- Bấm vào dòng → **panel chi tiết**; nhấp đúp vào từng trường trong panel để sửa nhanh; nút Sửa mở form đầy đủ, Hủy / Cập nhật quay lại chi tiết.
- Cột **Tỷ giá** (tỷ giá tháng của khoản, `*` khi chưa nhập) và cột **Tiền xưởng / Tiền ship**.
- Mã đơn Etsy là link mở đơn trong Shop Manager của Etsy.

## F04 Tiền xưởng / tiền ship

Nhập số tiền đã trả, % thuế trong số tiền, ID hóa đơn, ngày chi → app tạo / cập nhật **một khoản chi gắn với khoản thu** (nguồn "Từ khoản thu"). Ngoài EU gán loại "Tiền xưởng", trong EU gán loại "Phí ship". Nhập 0 là bỏ.

## F05 Chứng từ

Ảnh, PDF, Word, Excel, CSV, TXT, ZIP; tối đa 10 file / lần, 10 MB / file. Ảnh / PDF / TXT xem ngay trên trình duyệt, loại khác tải về.

## F06 Loại và phạm vi

- Loại thu, loại chi: thêm, đổi tên, xóa (chỉ xóa khi không còn khoản nào dùng, kể cả trong thùng rác).
- Phạm vi khoản chi: thêm, đổi tên, **xóa tự do** — khoản đang dùng chuyển về để trống phạm vi.

## F07 Đồng bộ Etsy

- Kết nối tài khoản Etsy bằng OAuth (PKCE); tự tìm Shop ID.
- Lấy đơn đã thanh toán trong khoảng ngày (tối đa 1 năm / lần), xem trước, chọn đơn rồi nhập.
- **Tự động đồng bộ**: bật / tắt, chu kỳ 15 phút · 30 phút · 1 giờ · 6 giờ · 1 ngày; mỗi lần lấy đơn 14 ngày gần nhất; nút "Đồng bộ ngay".
- Đơn Etsy nhập vào là dữ liệu gốc: chỉ xem / xóa, không sửa (trừ tiền xưởng / ship).

## F08 Tỷ giá

Nhập `1 EUR = ? USD` cho từng tháng (0,5 – 3); xem kèm tỷ giá ECB trung bình tháng để tham khảo; tháng chưa nhập dùng mặc định 1.

## F09 Báo cáo

Lọc theo thời gian, loại giao dịch, nguồn, **chọn nhiều loại thu / chi**, **nhóm loại** (đặt tên, quản lý dạng danh sách – chi tiết); tab Tổng quan / Theo ngày / Theo tháng / Theo loại thu / Theo loại chi; xuất Excel, PDF.

- **Excel tùy chọn** (nút duy nhất để xuất Excel): file chỉ gồm 2 sheet **Khoản thu** và **Khoản chi**. Chọn khoảng ngày (gõ hoặc chọn nhanh), sheet cần xuất và cột của từng sheet; dòng tổng cộng tự theo các cột đã chọn. Cuối cửa sổ có 2 nút **Excel (VI)** (file tiếng Việt) và **Excel (DE)** (file tiếng Đức). Lựa chọn được nhớ cho lần sau; các bộ lọc khác lấy theo trang Báo cáo.
  - File tiếng Đức: tên sheet, tiêu đề, tên cột, dòng tổng, khu vực / phương thức / nguồn và tên loại có sẵn được dịch (ưu tiên bản dịch ở trang Bản dịch, chưa có thì dùng bản dịch có sẵn); dữ liệu người dùng (tên sản phẩm, nội dung, ghi chú, tên nhóm tự đặt) giữ nguyên. Ngày dạng `dd.mm.yyyy`, tên file thêm `.de.xlsx`.
- **Bấm số liệu để xem chi tiết**: bấm ô tổng (doanh thu, lợi nhuận, chi phí…), dòng chú thích cơ cấu doanh mục / chi phí, hoặc tên sản phẩm bán chạy → mở tab mới tới Khoản thu / Khoản chi với đúng khoảng ngày, nguồn và loại / nhóm đang chọn. Ô liên quan cả thu lẫn chi (lợi nhuận ròng, số giao dịch khi xem "Tất cả") mở trang **Thu & chi** (`#/ledger`) ở tab mới: 2 tab con Khoản thu / Khoản chi dùng chung bộ lọc (trình duyệt chỉ cho mở 1 tab mỗi lần bấm nên không mở 2 tab riêng); trong ô có nút mở riêng từng trang.

## Bản dịch (`#/translations`)

- Web tự gom chữ giao diện khi hiển thị, kèm **trang đang hiện chữ** (chữ ở menu / thanh trên không thuộc trang nào). Chữ đã gom trước khi có chức năng này chỉ được ghi trang sau khi mở lại trang có chữ đó.
- Dưới mỗi chữ có dòng **Xem trên trang** với một nút cho mỗi trang có chữ đó: bấm mở trang ở **tab mới** và **khoanh viền nhấp nháy** quanh chữ, cuộn tới chỗ đó. Chữ đã dịch (đã lưu) thì tab mới hiện tiếng Đức, chưa dịch thì hiện tiếng Việt; tab đang dùng không đổi ngôn ngữ. Bản dịch chưa lưu thì nhắc lưu trước.
- Chữ nằm trong cửa sổ / menu phải bấm mở mới hiện, hoặc trong biểu đồ, thì tab mới báo không thấy trên màn hình.
- Bấm vào chữ gốc trên trang Bản dịch cũng mở trang đầu tiên có chữ đó (như nút đầu tiên của dòng Xem trên trang).
- **Sửa bản dịch ngay trên trang**: nút **Sửa bản dịch** trên thanh trên, cạnh nút đổi ngôn ngữ VI / DE (bấm được cả khi đang mở cửa sổ). Bật lên thì các chữ giao diện dịch được có viền đứt; **nhấn đúp** vào chữ để mở ô sửa tiếng Đức (chỗ điền số dùng ký hiệu [1], [2]… như trang Bản dịch), **Lưu** (hoặc Ctrl + Enter) là lưu vào từ điển và đổi chữ trên trang ngay. Khi đang bật, bấm chuột vào trang không chạy chức năng (tránh bấm nút hai lần); muốn sửa chữ trong cửa sổ thì mở cửa sổ trước rồi bật. Dữ liệu người dùng (tên sản phẩm, ghi chú, tên loại tự đặt) và số liệu không sửa được ở đây.

## F10 – F12

Lịch sử ghi mọi thao tác thêm / sửa / xóa / khôi phục / xóa vĩnh viễn và thay đổi từng trường, cả **sửa bản dịch** (bản dịch tiếng Đức cũ → mới, bỏ qua / khôi phục; lưu ở trang Bản dịch hay sửa ngay trên trang đều ghi; chữ web tự gom thì không ghi; lọc bằng mục "Bản dịch"); thùng rác giữ 30 ngày; khóa sổ chặn thêm / sửa / xóa trong kỳ đã qua (cho phép thêm GraceDays ngày đầu kỳ sau).

## F13 Trợ lý hỏi đáp (AI)

- API `POST /api/v1/chat` nhận cả hội thoại `{ "messages": [{ "role": "user", "content": "…" }] }` (tin đầu và tin cuối là của người dùng, tối đa 40 tin, mỗi tin tối đa 4000 ký tự) và trả câu trả lời của trợ lý.
- Nút tròn ở góc dưới phải mở khung chat: câu hỏi gợi ý, Enter để gửi (Shift + Enter xuống dòng), Esc để đóng, nút ↻ để bắt đầu lại. Hội thoại nhớ trong tab (chuyển trang / F5 vẫn còn, đóng tab thì mất). Gửi lỗi thì câu hỏi được trả lại ô nhập và hiện câu báo lỗi. Dưới mỗi câu trả lời ghi tên AI đã trả lời.
- Dùng được nhiều nhà cung cấp AI: **Claude**, **Gemini** và các dịch vụ kiểu **OpenAI** (OpenAI, DeepSeek, Groq, OpenRouter…). Nhập key ngay trên web: nút bánh răng **Cài đặt AI** trong khung trợ lý (API `GET` / `PUT /api/v1/ai-settings`). Ô key là ô mật khẩu; bỏ trống = giữ key cũ, có ô "Xóa key này"; lưu xong trang chỉ hiện `••••` + 4 ký tự cuối, backend không bao giờ trả nguyên key ra trang. Cài đặt ghi vào file riêng `backend/Host/Fin.Host.Api/ai.settings.json` (không đưa lên git; cũng sửa tay được, mẫu ở `ai.settings.example.json`) và có hiệu lực ngay, không cần khởi động lại. Chỉ cần điền một nhà; chọn được AI hỏi trước. `Order` là thứ tự thử: nhà chưa điền key thì bỏ qua, nhà đang thử lỗi (hết credit, key sai, quá tải, mất mạng…) thì tự chuyển nhà tiếp theo; tất cả lỗi thì báo lý do của từng nhà. Chưa điền key nào thì báo "Chưa cấu hình AI".
- Hiện trợ lý **chưa đọc được dữ liệu**: hỏi số liệu thì trợ lý trả lời là chưa xem được và chỉ sang trang tương ứng, không đoán số. Bước sau: thêm công cụ chỉ đọc (dùng lại query của trang Báo cáo, Thu & chi, Thống kê Etsy, Tỷ giá) để số liệu trả lời khớp với các trang đó, và khung chat trên giao diện.
- Câu hỏi và hội thoại được gửi qua Internet tới nhà cung cấp AI đang dùng.
