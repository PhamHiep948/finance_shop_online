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
| F13 | Nhiều shop (key Etsy riêng từng shop, xem theo shop) | ô chọn shop + hộp "Quản lý shop" trên thanh trên cùng | Có |

## F01 Tổng quan

Doanh thu, chi phí, lợi nhuận và số giao dịch trong 7 ngày qua; biểu đồ xu hướng; doanh thu theo kênh; sản phẩm bán chạy; phân bổ ngoại tệ.

## F02 / F03 Khoản thu, khoản chi

- Bảng nhiều cột, **chọn cột hiển thị** và thứ tự cột (lưu trên trình duyệt).
- 3 ô tổng **theo đúng bộ lọc đang chọn**: số đơn / số khoản, tổng trước thuế, tổng sau thuế.
- Bộ lọc: thời gian (gõ `dd/mm/yyyy` hoặc chọn lịch), **chọn nhiều nhóm sản phẩm / loại chi cùng lúc** (tick từng loại hoặc tick cả một nhóm loại đã lưu — dùng chung với trang Báo cáo; lưu được các loại đang tick thành nhóm mới ngay trong bộ lọc), nguồn (nhập tay / Etsy / từ khoản thu), khu vực (trong / ngoài EU), trạng thái đơn hoặc phạm vi.
- Mở từ trang Báo cáo (tab mới) thì nhận sẵn bộ lọc qua địa chỉ: `#/incomes?from=yyyy-mm-dd&to=yyyy-mm-dd&cats=1,23&src=ETSY` (`cats=none` = chưa phân nhóm; còn có `region`, `origin`, `status`, `check`, `q`).
- Tìm kiếm: tên sản phẩm, mã đơn, **ID hóa đơn tiền xưởng / ship** (khoản thu); nội dung, bên nhận, ID hóa đơn, mã đơn (khoản chi).
- Bấm vào dòng → **panel chi tiết**; nhấp đúp vào từng trường trong panel để sửa nhanh; nút Sửa mở form đầy đủ, Hủy / Cập nhật quay lại chi tiết.
- Cột **Tỷ giá** (tỷ giá tháng của khoản, `*` khi chưa nhập) và cột **Tiền xưởng / Tiền ship**.
- Mã đơn Etsy là link mở đơn trong Shop Manager của Etsy.
- **Kiểm tra khoản chi**: mỗi khoản chi có nhãn **Đã kiểm tra** (khóa), **Chờ kiểm tra** (đủ thông tin), **Chưa có hóa đơn** (thiếu ID hoặc file hóa đơn) hoặc **Thiếu N mục** (rê chuột xem thiếu gì); lọc ở ô "Kiểm tra": Đã kiểm tra / Chờ kiểm tra / Thiếu thông tin (gồm cả khoản chưa có hóa đơn) (`check=checked|ready|incomplete` trên địa chỉ). Panel chi tiết có mục **Kiểm tra** liệt kê ✓ / ✗ từng mục bắt buộc (nội dung, loại chi, số tiền, bên nhận, phạm vi nguồn, ID hóa đơn, file hóa đơn); nút **Đánh dấu kiểm tra** ở đầu panel (cạnh nút Sửa) chỉ bấm được khi đủ. Đã kiểm tra thì không sửa / xóa / đổi chứng từ được, kể cả tiền xưởng / ship ở khoản thu; nút đầu panel đổi thành **Bỏ kiểm tra**, bấm một lần là mở khóa ngay (đổi qua lại nhanh, mỗi lần đều ghi lịch sử).
- **Trạng thái đơn** (khoản thu): người dùng tự tạo ở nút **Trạng thái** (tên + màu nhãn, bấm ô màu là đổi màu ngay), chọn một trạng thái **Mặc định**. Đơn thêm tay không chọn trạng thái và đơn Etsy nhập về (tay hoặc tự động) nhận trạng thái mặc định — không lấy trạng thái của Etsy. Đổi trạng thái của từng đơn trong panel chi tiết hoặc trong form; lọc theo trạng thái ở hàng bộ lọc. Lần chạy migration đầu tạo sẵn: Chờ xử lý, Đang làm, Đã gửi hàng, Hoàn thành (mặc định); các khoản thu cũ nhận trạng thái mặc định.

## F04 Tiền xưởng / tiền ship

Nhập số tiền đã trả, % thuế trong số tiền, ID hóa đơn, ngày chi → app tạo / cập nhật **một khoản chi gắn với khoản thu** (nguồn "Từ khoản thu"). Ngoài EU gán loại "Tiền xưởng", trong EU gán loại "Phí ship". Nhập 0 là bỏ.

## F05 Chứng từ

Ảnh, PDF, Word, Excel, CSV, TXT, ZIP; tối đa 10 file / lần, 10 MB / file. Ảnh / PDF / TXT xem ngay trên trình duyệt, loại khác tải về.

## F06 Loại và phạm vi

- Loại thu, loại chi: thêm, đổi tên, xóa (chỉ xóa khi không còn khoản nào dùng, kể cả trong thùng rác).
- Phạm vi khoản chi: thêm, đổi tên, **xóa tự do** — khoản đang dùng chuyển về để trống phạm vi.

## F07 Đồng bộ Etsy

- Chọn shop ở đầu hộp "Đồng bộ Etsy" (mặc định là shop đang xem ở thanh trên cùng); đơn nhập vào thuộc shop đó.
- Kết nối tài khoản Etsy của từng shop bằng OAuth (PKCE); tự tìm Shop ID.
- Lấy đơn đã thanh toán trong khoảng ngày (tối đa 1 năm / lần), xem trước, chọn đơn rồi nhập.
- **Tự động đồng bộ**: bật / tắt, chu kỳ 15 phút · 30 phút · 1 giờ · 6 giờ · 1 ngày; mỗi lần lấy đơn 14 ngày gần nhất của **mọi shop đã kết nối**; nút "Đồng bộ ngay".
- Đơn Etsy nhập vào là dữ liệu gốc: chỉ xem / xóa, không sửa (trừ nhóm sản phẩm, trạng thái đơn, số tiền, loại tiền và tiền xưởng / ship).
- Đơn nhập về nhận **trạng thái mặc định** người dùng đã chọn (không lấy trạng thái từ Etsy).

## F13 Nhiều shop

- **Quản lý shop** (nút bánh răng cạnh ô chọn shop, hoặc "Thêm shop" khi chưa có shop nào): thêm shop (tên, màu nhãn, Keystring, Shared Secret, mã shop Etsy nếu muốn tự điền), đổi tên / màu, thay key, **Kết nối Etsy** / **Ngắt kết nối** từng shop, xóa shop không còn khoản nào. Key chỉ hiện 4 ký tự cuối; ô key để trống khi sửa là giữ key cũ.
- **Ô chọn shop** trên thanh trên cùng: Tất cả shop / từng shop / Không thuộc shop. Tổng quan, Báo cáo (và file Excel / PDF xuất ra), Khoản thu, Khoản chi chỉ tính khoản của shop đang chọn; lựa chọn được nhớ trên trình duyệt.
- Khoản thu / chi có nhãn shop (khi có từ 2 shop) và ô **Shop** trong form (mặc định là shop đang xem); đơn và phí quảng cáo Etsy giữ shop đã đồng bộ.
- Trang **Sản phẩm & Quảng cáo** xem từng shop (ô chọn shop đầu trang).
- Nâng cấp từ bản một shop: key / token cũ tự chuyển sang shop đầu tiên ("Shop Etsy" nếu chưa có shop), dữ liệu Etsy cũ được gán cho shop đó khi chạy migration.

## F08 Tỷ giá

Nhập `1 EUR = ? USD` cho từng tháng (0,5 – 3); xem kèm tỷ giá ECB trung bình tháng để tham khảo; tháng chưa nhập dùng mặc định 1.

## F09 Báo cáo

Lọc theo thời gian, loại giao dịch, nguồn, **chọn nhiều loại thu / chi**, **nhóm loại** (đặt tên, quản lý dạng danh sách – chi tiết); tab Tổng quan / Theo ngày / Theo tháng / Theo loại thu / Theo loại chi; xuất Excel, PDF.

- **Excel tùy chọn** (nút duy nhất để xuất Excel): file gồm sheet **Khoản thu**, **Khoản chi** và thêm **mỗi nhóm loại được tick một sheet riêng** mang tên nhóm. Sheet nhóm có bảng khoản thu, bảng khoản chi thuộc các loại của nhóm (theo thời gian, loại giao dịch, nguồn đang chọn; không theo loại đang tick ở trang), cuối sheet là tổng thu / chi trước thuế và chênh lệch (công thức Excel, sửa số vẫn tự tính lại). Tên sheet bỏ các ký tự Excel không nhận (`: \ / ? * [ ]`), tối đa 31 ký tự, trùng tên thì thêm " (2)". Chọn khoảng ngày (gõ hoặc chọn nhanh), sheet / nhóm cần xuất và cột của bảng khoản thu / chi; dòng tổng cộng tự theo các cột đã chọn. Cuối cửa sổ có 2 nút **Excel (VI)** (file tiếng Việt) và **Excel (DE)** (file tiếng Đức). Lựa chọn được nhớ cho lần sau; các bộ lọc khác lấy theo trang Báo cáo.
  - File tiếng Đức: tên sheet, tiêu đề, tên cột, dòng tổng, khu vực / phương thức / nguồn và tên loại có sẵn được dịch (ưu tiên bản dịch ở trang Bản dịch, chưa có thì dùng bản dịch có sẵn); dữ liệu người dùng (tên sản phẩm, nội dung, ghi chú, tên nhóm tự đặt) giữ nguyên. Ngày dạng `dd.mm.yyyy`, tên file thêm `.de.xlsx`.
- **Bấm số liệu để xem chi tiết**: bấm ô tổng (doanh thu, lợi nhuận, chi phí…), dòng chú thích cơ cấu doanh mục / chi phí, hoặc tên sản phẩm bán chạy → mở tab mới tới Khoản thu / Khoản chi với đúng khoảng ngày, nguồn và loại / nhóm đang chọn. Ô liên quan cả thu lẫn chi (lợi nhuận ròng, số giao dịch khi xem "Tất cả") mở trang **Thu & chi** (`#/ledger`) ở tab mới: 2 tab con Khoản thu / Khoản chi dùng chung bộ lọc (trình duyệt chỉ cho mở 1 tab mỗi lần bấm nên không mở 2 tab riêng); trong ô có nút mở riêng từng trang.
- **Nút "?" cách tính**: góc phải trên mỗi ô chỉ số (trang Báo cáo, Khoản thu, Khoản chi, Tổng quan) có nút "?"; bấm vào hiện công thức và phép tính với chính số đang hiện (ví dụ Lợi nhuận ròng = Tổng doanh thu − Chi phí vận hành = …), kèm cách quy đổi tiền. Bấm ra ngoài hoặc Esc để đóng; bấm "?" không mở tab chi tiết.

## Bản dịch (`#/translations`)

- Web tự gom chữ giao diện khi hiển thị, kèm **trang đang hiện chữ** (chữ ở menu / thanh trên không thuộc trang nào). Chữ đã gom trước khi có chức năng này chỉ được ghi trang sau khi mở lại trang có chữ đó.
- Dưới mỗi chữ có dòng **Xem trên trang** với một nút cho mỗi trang có chữ đó: bấm mở trang ở **tab mới** và **khoanh viền nhấp nháy** quanh chữ, cuộn tới chỗ đó. Chữ đã dịch (đã lưu) thì tab mới hiện tiếng Đức, chưa dịch thì hiện tiếng Việt; tab đang dùng không đổi ngôn ngữ. Bản dịch chưa lưu thì nhắc lưu trước.
- Chữ nằm trong cửa sổ / menu phải bấm mở mới hiện, hoặc trong biểu đồ, thì tab mới báo không thấy trên màn hình.
- Bấm vào chữ gốc trên trang Bản dịch cũng mở trang đầu tiên có chữ đó (như nút đầu tiên của dòng Xem trên trang).
- **Sửa bản dịch ngay trên trang**: nút **Sửa bản dịch** trên thanh trên, cạnh nút đổi ngôn ngữ VI / DE (bấm được cả khi đang mở cửa sổ). Bật lên thì các chữ giao diện dịch được có viền đứt; **nhấn đúp** vào chữ để mở ô sửa tiếng Đức (chỗ điền số dùng ký hiệu [1], [2]… như trang Bản dịch), **Lưu** (hoặc Ctrl + Enter) là lưu vào từ điển và đổi chữ trên trang ngay. Khi đang bật, bấm chuột vào trang không chạy chức năng (tránh bấm nút hai lần); muốn sửa chữ trong cửa sổ thì mở cửa sổ trước rồi bật. Dữ liệu người dùng (tên sản phẩm, ghi chú, tên loại tự đặt) và số liệu không sửa được ở đây.

## F10 – F12

Lịch sử ghi mọi thao tác thêm / sửa / xóa / khôi phục / xóa vĩnh viễn và thay đổi từng trường, cả **sửa bản dịch** (bản dịch tiếng Đức cũ → mới, bỏ qua / khôi phục; lưu ở trang Bản dịch hay sửa ngay trên trang đều ghi; chữ web tự gom thì không ghi; lọc bằng mục "Bản dịch"); thùng rác giữ 30 ngày; khóa sổ chặn thêm / sửa / xóa trong kỳ đã qua (cho phép thêm GraceDays ngày đầu kỳ sau).
