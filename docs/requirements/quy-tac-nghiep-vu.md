# Quy tắc nghiệp vụ

Mỗi quy tắc ghi kèm nơi cài đặt trong code để tra cứu nhanh.

## Tiền và thuế

| ID | Quy tắc | Cài đặt |
|---|---|---|
| BR-01 | Số tiền lưu theo **loại tiền người dùng chọn** ở ô "Lưu bằng" (USD hoặc EUR, cột `currency_code`; đổi loại tiền thì các số giữ nguyên), 2 chữ số thập phân, làm tròn `AwayFromZero`; quy đổi chỉ khi hiển thị / cộng báo cáo | `LedgerEntry.AfterTax / BeforeTax` |
| BR-02 | Khoản nhập tay: sau thuế = trước thuế × (1 + % thuế) | `LedgerEntry.SetAmounts` |
| BR-03 | Đơn Etsy **trong EU** (27 nước): tiền nhận về (tạm tính + ship) là tiền **sau thuế**; trước thuế = nhận về ÷ (1 + `EuVatPercent`, mặc định 19%) | `EtsyOrderMapper` |
| BR-04 | Đơn Etsy **ngoài EU**: trước thuế = tạm tính + ship; % thuế = thuế Etsy thu ÷ trước thuế | `EtsyOrderMapper` |
| BR-05 | Đơn Etsy và tiền xưởng / ship giữ **đúng số tiền thực nhận / thực trả**, không tính lại từ số đã làm tròn | `SetAmounts(…, keepAmountAfterTax)` |

## Tỷ giá

| ID | Quy tắc | Cài đặt |
|---|---|---|
| BR-10 | Tỷ giá nhập theo **tháng**: 1 EUR = ? USD, từ 0,5 đến 3 | `SetMonthlyRateValidator` |
| BR-11 | Tháng chưa nhập (chưa có thông báo) → **mặc định 1** khi hiển thị / cộng báo cáo. Đơn và phí quảng cáo Etsy lưu đúng loại tiền Etsy trả về, không quy đổi lúc nhập (tháng phí quảng cáo có nhiều loại tiền thì ghi số đã quy sang USD) | `EtsyOrderMapper`, `EtsyAdsCalculator`, `frontend/js/format.js` |
| BR-12 | Hiển thị EUR: mỗi khoản quy đổi theo tỷ giá **ngày / tháng của chính khoản đó**, rồi mới cộng — áp dụng như nhau cho trang Tổng quan, Khoản thu / chi, các chỉ số và biểu đồ trang Báo cáo, file Excel và PDF (không quy cả tổng theo tỷ giá hôm nay). Thuế đầu ra ở Báo cáo = tổng (sau thuế − trước thuế), giống ô "Thuế" ở trang Khoản thu. Lợi nhuận mỗi đơn = trước thuế đã quy đổi − tiền xưởng / ship trước thuế đã quy đổi (trừ trên hai số đang hiện, không tính bằng USD rồi mới đổi) | `frontend` (`toDisplay`, `rowMoney`, `profitIn`) |
| BR-13 | Tỷ giá ECB chỉ để tham khảo trên trang Tỷ giá | `FrankfurterEcbRateProvider` |

## Khoản thu / chi

| ID | Quy tắc | Cài đặt |
|---|---|---|
| BR-20 | Bắt buộc: ngày `yyyy-MM-dd`, mô tả (≤ 500 ký tự), loại, số tiền ≥ 0, % thuế 0–100 | `LedgerEntryRequestValidator` |
| BR-21 | Loại phải thuộc đúng nhóm (loại thu cho khoản thu, loại chi cho khoản chi) | `Create/UpdateLedgerEntryHandler` |
| BR-22 | Khoản nhập từ **Etsy** chỉ xem / xóa, không sửa (ngoại trừ tiền xưởng / ship) | `UpdateLedgerEntryHandler` |
| BR-23 | Sửa khoản không làm mất nguồn (`source`) và liên kết khoản thu (`linked_income_id`) | `LedgerEntryAssembler` không đụng 2 trường này |
| BR-24 | **Trạng thái đơn** do người dùng tự tạo (tên + màu `#RRGGBB`), không lấy từ Etsy; chỉ khoản thu có trạng thái. Luôn có đúng một trạng thái **mặc định**: khoản thu thêm tay không chọn trạng thái và đơn Etsy nhập về nhận trạng thái này | `CreateLedgerEntryHandler`, `EtsyOrderImporter`, `Create/UpdateOrderStatusHandler` |
| BR-25 | Đổi trạng thái đơn được cả với đơn Etsy và đơn thuộc kỳ đã khóa sổ (không ảnh hưởng số tiền); có ghi lịch sử | `SetIncomeStatusHandler` |
| BR-26 | Không xóa được trạng thái mặc định; xóa trạng thái khác thì mọi đơn của nó (kể cả trong thùng rác) chuyển sang trạng thái mặc định | `DeleteOrderStatusHandler` |
| BR-27 | Khoản thu / chi có thể gắn với một **shop** (để trống = không thuộc shop nào). Đơn và phí quảng cáo Etsy luôn thuộc shop đã đồng bộ và không đổi shop được; khoản thêm tay đổi / bỏ shop tự do. Khoản thu đổi shop thì tiền xưởng / ship gắn với nó (kể cả trong thùng rác) đổi theo | `Create/UpdateLedgerEntryHandler`, `SetIncomeCostHandler` |
| BR-28 | Chọn shop ở thanh trên cùng ("Tất cả shop", một shop, hoặc "Không thuộc shop") thì Tổng quan, Báo cáo (kể cả file Excel / PDF), Khoản thu / chi chỉ tính khoản của lựa chọn đó. Tiền xưởng / ship của một đơn luôn tính theo đơn, không theo shop đang xem | `store.js` (`applyShopFilter`) |
| BR-29 | Shop: tên không trùng, màu `#RRGGBB`. Chỉ xóa được shop không còn khoản nào (kể cả trong thùng rác); xóa shop thì xóa luôn key / token Etsy của shop | `Create/Update/DeleteShopHandler` |

## Tiền xưởng / tiền ship

| ID | Quy tắc | Cài đặt |
|---|---|---|
| BR-30 | Mỗi khoản thu có tối đa **một** khoản chi tiền xưởng / ship gắn kèm (`source = LINKED`) | `SetIncomeCostHandler` |
| BR-31 | Ngoài EU → loại "Tiền xưởng"; trong EU → loại "Phí ship" (tự tạo loại nếu chưa có) | `SetIncomeCostHandler` |
| BR-32 | Số nhập là số **đã trả, gồm thuế**; trước thuế = số đã trả ÷ (1 + % thuế) | `SetIncomeCostHandler.SetPaidAmount` |
| BR-33 | Sửa lại tiền xưởng chỉ đổi số tiền, % thuế, ngày, ID hóa đơn, mã đơn; giữ mô tả / loại / ghi chú người dùng đã sửa | `SetIncomeCostHandler.UpdateAsync` |
| BR-34 | Số tiền 0 → khoản chi gắn kèm vào thùng rác | `SetIncomeCostHandler.RemoveAsync` |

## Loại, phạm vi, nhóm

| ID | Quy tắc | Cài đặt |
|---|---|---|
| BR-40 | Tên loại / phạm vi / nhóm: 1–150 ký tự, không trùng (không phân biệt hoa thường) | Validators, `NameExistsAsync` |
| BR-41 | Loại thu / chi chỉ xóa được khi không còn khoản nào dùng, **kể cả trong thùng rác** | `DeleteCategoryHandler` |
| BR-42 | Phạm vi khoản chi **xóa tự do**: mọi khoản đang dùng (cả thùng rác) chuyển về để trống; trừ khi còn khoản chi **đã kiểm tra** dùng phạm vi đó (`CAT_ERR_003`, xem BR-66) | `DeleteCategoryHandler.DeleteScopeAsync` |
| BR-43 | Nhóm loại chỉ là danh sách id loại để chọn nhanh trong báo cáo; xóa nhóm không ảnh hưởng loại | `CategoryGroup` |

## Etsy

| ID | Quy tắc | Cài đặt |
|---|---|---|
| BR-50 | Chỉ lấy đơn **đã thanh toán**, bỏ đơn đã hủy và đơn hoàn tiền toàn bộ | `EtsyClient.GetPaidReceiptsAsync` |
| BR-51 | Đơn hoàn tiền **một phần** giữ nguyên số tiền, thêm ghi chú số tiền đã hoàn | `EtsyOrderMapper` |
| BR-52 | Không nhập trùng: so mã đơn với mọi khoản thu kênh `ETSY_STORE`, **kể cả trong thùng rác** | `GetExistingOrderCodesAsync` |
| BR-53 | Đơn Etsy được nhập cả vào kỳ đã khóa sổ (để bổ sung đơn tháng / quý trước) | `EtsyOrderImporter` |
| BR-57 | Đơn Etsy nhập về (tay hoặc tự động) nhận trạng thái đơn **mặc định** người dùng đã chọn | `EtsyOrderImporter` |
| BR-58 | **Nhiều shop**: mỗi shop có key app Etsy (Keystring, Shared Secret) và token đăng nhập riêng, lưu trong file `etsy.shops.json` trên máy (không ở database, không đưa lên git, không bao giờ trả key về trình duyệt). Đổi sang key khác hoặc đổi mã shop Etsy thì phải kết nối lại | `FileEtsyShopSecretStore`, `EtsyClients`, `UpdateShopHandler` |
| BR-59 | Đơn, phí quảng cáo (mỗi shop mỗi tháng một khoản chi), lượt xem sản phẩm lấy về được gắn với shop đã lấy. Đồng bộ tự động chạy lần lượt qua mọi shop đã kết nối; shop lỗi không chặn shop khác, lỗi ghi kèm tên shop | `EtsyOrderImporter`, `EtsyAdsImporter`, `EtsyListingStats`, `EtsyAutoSyncRunner` |
| BR-59a | Cấu hình kiểu một shop cũ (key trong `etsy.settings.json`, token trong `etsy.tokens.json`) tự chuyển sang shop đầu tiên khi API khởi động lần đầu; dữ liệu Etsy cũ chưa có shop được gán cho shop đầu tiên khi chạy migration | `EtsyLegacyShopMigrator`, `FinanceSeeder` |
| BR-54 | Loại gán cho đơn Etsy: `Etsy:DefaultCategoryId`; không còn thì lấy loại thu đầu tiên | `EtsyOrderImporter.ResolveCategoryAsync` |
| BR-55 | Mỗi lần lấy tối đa 1 năm đơn; đồng bộ tự động lấy 14 ngày gần nhất | `GetEtsyOrdersHandler`, `EtsyAutoSyncRunner` |
| BR-56 | Đồng bộ tự động chỉ chạy khi đã bật **và** có ít nhất một shop đã kết nối Etsy; lỗi ghi vào `lastError`, không làm dừng tác vụ nền | `EtsyAutoSyncRunner` |

## Khóa sổ, thùng rác, lịch sử

| ID | Quy tắc | Cài đặt |
|---|---|---|
| BR-60 | Khóa sổ theo **quý** (mặc định) hoặc **tháng**; kỳ X còn sửa được tới hết ngày thứ `GraceDays` (mặc định 1) của kỳ sau | `PeriodLockPolicy` |
| BR-61 | Kỳ đã khóa: không thêm / sửa / xóa / khôi phục khoản, không thêm / xóa chứng từ, không chuyển khoản sang kỳ đã khóa | Các handler gọi `PeriodLockPolicy.Check` |
| BR-62 | Xóa = chuyển vào thùng rác; xóa khoản thu kéo theo tiền xưởng / ship (trừ khi kỳ của khoản chi đã khóa) | `DeleteLedgerEntryHandler` |
| BR-63 | Thùng rác giữ **30 ngày**; quá hạn tự xóa vĩnh viễn (khi khởi động API và khi mở thùng rác) | `TrashPurger`, `TrashCleanupWorker` |
| BR-64 | Xóa vĩnh viễn xóa dòng, chứng từ (dòng + file); lịch sử vẫn giữ | `TrashPurger` |
| BR-65 | Lịch sử ghi mọi thao tác; với sửa khoản, chỉ ghi khi có ít nhất một trường đổi | `AuditTrail` |
| BR-66 | Khoản chi đánh dấu **Đã kiểm tra** được khi có đủ: nội dung, loại chi, số tiền > 0, bên nhận, phạm vi nguồn, ID hóa đơn và ít nhất **một file chứng từ** của chính khoản chi (chứng từ của khoản thu không tính); thiếu mục nào → `LED_ERR_005` kèm tên các mục thiếu. Danh sách mục thiếu trả kèm mỗi khoản chi (`missingForCheck`) | `ExpenseCheck`, `SetExpenseCheckedHandler` |
| BR-67 | Khoản chi đã kiểm tra bị **khóa**: không sửa, không xóa, không thêm / xóa chứng từ, đồng bộ phí quảng cáo Etsy bỏ qua; tiền xưởng / ship đã kiểm tra chỉ nhận lại đúng giá trị cũ, khoản thu không đổi shop được; xóa khoản thu thì giữ lại tiền xưởng / ship đã kiểm tra (`LED_ERR_004`). Bấm **Bỏ kiểm tra** (đổi ngay, không hỏi lại) để mở khóa. Đánh dấu / bỏ kiểm tra làm được cả trong kỳ đã khóa sổ và đều ghi lịch sử | `UpdateLedgerEntryHandler`, `DeleteLedgerEntryHandler`, `SetIncomeCostHandler`, `UploadAttachmentsHandler`, `DeleteAttachmentHandler`, `EtsyAdsImporter` |

## Chứng từ

| ID | Quy tắc | Cài đặt |
|---|---|---|
| BR-70 | Định dạng: jpg, jpeg, png, gif, webp, pdf, txt, csv, doc, docx, xls, xlsx, zip | `AttachmentRules` |
| BR-71 | Tối đa 10 file / lần, 10 MB / file, không nhận file rỗng; một file sai → cả lần tải bị từ chối | `UploadAttachmentsHandler` |
| BR-72 | File lưu với tên ngẫu nhiên trong `uploads/`; tên gốc chỉ lưu trong database | `LocalAttachmentFileStore` |
