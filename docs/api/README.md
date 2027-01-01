# API

- Gốc: `http://localhost:5000/api/v1` (đường dẫn theo phiên bản `v{version}`; hiện chỉ có `v1`).
- Kiểm tra sống: `GET http://localhost:5000/health` → `{"status":"healthy"}`.
- Swagger (chỉ môi trường Development): `http://localhost:5000/swagger`.
- Không cần đăng nhập. CORS mở cho các origin trong `Cors:Origins` (Vite 5173, Live Server 5500).

## Định dạng kết quả — `Response<T>`

```json
{ "succeeded": true, "message": null, "errorCode": null, "errors": null, "data": { } }
```

| Tình huống | HTTP | Body |
|---|---|---|
| Thành công | 200 | `succeeded: true`, kết quả trong `data` |
| Lỗi nghiệp vụ (trùng tên, khóa sổ, không tìm thấy…) | 200 | `succeeded: false`, `errorCode`, `message` tiếng Việt |
| Dữ liệu gửi lên sai | 400 | `succeeded: false`, `errors: ["…"]`, `message` = các lỗi ghép lại |
| Lỗi Etsy / lỗi ứng dụng có chủ đích | 400 | `message` |
| Không kết nối được MySQL | 500 | `message: "Không kết nối được MySQL…"` |

Ngoại lệ không bọc `Response<T>`: `GET /attachments/{id}` (trả file), `GET /etsy/connect` và `GET /etsy/callback` (chuyển hướng), `GET /health`.

## Danh sách endpoint

### Cài đặt

| Method | Đường dẫn | Use case | `data` |
|---|---|---|---|
| GET | `/settings` | `GetSettingsQuery` | `{ periodLock: { enabled, period, graceDays, today } }` |

### Loại thu / loại chi / phạm vi — `{type}` = `income` · `expense` · `scope`

| Method | Đường dẫn | Use case | Ghi chú |
|---|---|---|---|
| GET | `/categories/{type}` | `GetCategoriesQuery` | `[{ id, name, used }]` — `used` = số khoản đang dùng |
| POST | `/categories/{type}` | `CreateCategoryCommand` | body `{ name }` (1–150 ký tự) |
| PUT | `/categories/{type}/{id}` | `RenameCategoryCommand` | body `{ name }` |
| DELETE | `/categories/{type}/{id}` | `DeleteCategoryCommand` | loại đang dùng → `CAT_ERR_003`; phạm vi xóa tự do |

### Nhóm loại (báo cáo)

| Method | Đường dẫn | Use case | Ghi chú |
|---|---|---|---|
| GET | `/category-groups` | `GetCategoryGroupsQuery` | `[{ id, name, categoryIds }]` |
| POST | `/category-groups` | `CreateCategoryGroupCommand` | body `{ name, categoryIds }` → `{ id }` |
| PUT | `/category-groups/{id}` | `UpdateCategoryGroupCommand` | body `{ name? , categoryIds? }` (gửi trường nào sửa trường đó) |
| DELETE | `/category-groups/{id}` | `DeleteCategoryGroupCommand` | |

### Trạng thái đơn (`/order-statuses`)

| Method | Đường dẫn | Use case | Ghi chú |
|---|---|---|---|
| GET | `/order-statuses` | `GetOrderStatusesQuery` | `[{ id, name, color, isDefault, used }]` — `used` = số khoản thu đang ở trạng thái này |
| POST | `/order-statuses` | `CreateOrderStatusCommand` | body `{ name, color?, isDefault? }`; `color` dạng `#RRGGBB` (trống = xám); trùng tên → `STS_ERR_002`; trạng thái đầu tiên luôn là mặc định |
| PUT | `/order-statuses/{id}` | `UpdateOrderStatusCommand` | body `{ name?, color?, isDefault? }` (gửi trường nào sửa trường đó); `isDefault: true` bỏ cờ mặc định của trạng thái khác |
| DELETE | `/order-statuses/{id}` | `DeleteOrderStatusCommand` | trạng thái mặc định → `STS_ERR_003`; đơn đang dùng chuyển sang trạng thái mặc định |

### Shop (`/shops`)

Key Etsy của shop lưu trong file `etsy.shops.json` trên máy chạy API, không bao giờ trả về.

| Method | Đường dẫn | Use case | Ghi chú |
|---|---|---|---|
| GET | `/shops` | `GetShopsQuery` | `[{ id, name, color, used, configured, apiKeyHint, connected, etsyShopId, manualEtsyShopId }]` — `used` = số khoản chưa xóa; `apiKeyHint` = 4 ký tự cuối ApiKey; không gọi Etsy (kiểm tra key thật bằng `/etsy/status`) |
| POST | `/shops` | `CreateShopCommand` | body `{ name, color?, apiKey?, sharedSecret?, etsyShopId? }`; trùng tên → `SHP_ERR_002` |
| PUT | `/shops/{id}` | `UpdateShopCommand` | body như trên, trường null giữ nguyên; `apiKey` / `sharedSecret` để trống cũng giữ nguyên; đổi `apiKey` khác hoặc đổi `etsyShopId` thì bỏ token (phải kết nối lại) |
| DELETE | `/shops/{id}` | `DeleteShopCommand` | còn khoản (kể cả thùng rác) → `SHP_ERR_003`; xóa luôn key / token |

### Khoản thu (`/incomes`) và khoản chi (`/expenses`)

| Method | Đường dẫn | Use case | Ghi chú |
|---|---|---|---|
| GET | `/{incomes|expenses}?page&pageSize&search&dateFrom&dateTo` | `GetLedgerEntriesQuery` | `{ items, page, pageSize, totalItems, totalPages }`, `pageSize` ≤ 100 |
| GET | `/{…}/{id}` | `GetLedgerEntryByIdQuery` | |
| POST | `/{…}` | `CreateLedgerEntryCommand` | body: `date, description, categoryId, statusId, shopId, amount, taxPercent, orderCode, saleRegion, salesChannel, productQty, payee, originScope, paymentMethod, referenceCode, unitPrice, itemTotal, discountAmount, discountCode, subtotal, shippingAmount, taxAmount, note, invoiceId` |
| PUT | `/{…}/{id}` | `UpdateLedgerEntryCommand` | khoản Etsy → `LED_ERR_002` |
| DELETE | `/{…}/{id}` | `DeleteLedgerEntryCommand` | chuyển vào thùng rác |
| PUT | `/expenses/{id}/check` | `SetExpenseCheckedCommand` | body `{ checked }`; `true` = đánh dấu đã kiểm tra (thiếu mục → `LED_ERR_005`), `false` = bỏ kiểm tra; làm được cả trong kỳ đã khóa sổ; trả về khoản chi |
| PUT | `/incomes/{id}/status` | `SetIncomeStatusCommand` | body `{ statusId }`; đổi được cả đơn Etsy và kỳ đã khóa sổ; trạng thái không có → `STS_ERR_001` |
| PUT | `/incomes/{id}/cost` | `SetIncomeCostCommand` | body `{ amount, currencyCode, taxPercent, invoiceId, date }` (`currencyCode` USD / EUR = loại tiền đã gõ, trống = USD); `amount` = 0 → bỏ; trả khoản chi hoặc `null` |
| GET | `/{…}/{id}/attachments` | `GetAttachmentsQuery` | `[{ id, entryId, originalName, contentType, size, createdAt }]` |
| POST | `/{…}/{id}/attachments` | `UploadAttachmentsCommand` | `multipart/form-data`, trường `files`, tối đa 10 file × 10 MB |

Mỗi khoản (`LedgerEntryResponse`) gồm: `id, kind, date, description, categoryId, statusId, shopId, amount, taxPercent, amountAfterTax, currencyCode, orderCode, saleRegion, salesChannel, productQty, payee, originScope, paymentMethod, source, linkedIncomeId, referenceCode, unitPrice, itemTotal, discountAmount, discountCode, subtotal, shippingAmount, taxAmount, note, invoiceId, attachmentCount, createdAt, updatedAt, deletedAt, checkedAt, missingForCheck`. `checkedAt` = lúc đánh dấu đã kiểm tra (null = chưa); `missingForCheck` = mã các mục còn thiếu để kiểm tra khoản chi (`description, category, amount, payee, originScope, invoiceId, invoiceFile`; khoản thu luôn rỗng). Số tiền lưu đúng loại tiền lúc nhập (`currencyCode` = `USD` hoặc `EUR`, không quy đổi); body thêm / sửa gửi kèm `currencyCode` (trống = USD, loại khác bị từ chối).

### Chứng từ

| Method | Đường dẫn | Ghi chú |
|---|---|---|
| GET | `/attachments/{id}` | trả file; ảnh / PDF / TXT mở trên trình duyệt, `?download=1` để tải về |
| DELETE | `/attachments/{id}` | `DeleteAttachmentCommand` |

### Thùng rác

| Method | Đường dẫn | Use case | Ghi chú |
|---|---|---|---|
| GET | `/trash` | `GetTrashQuery` | `{ retentionDays: 30, items }`; tự dọn khoản quá hạn trước khi trả |
| POST | `/trash/{id}/restore` | `RestoreEntryCommand` | khôi phục cả tiền xưởng / ship đi kèm |
| DELETE | `/trash/{id}` | `PurgeEntryCommand` | xóa vĩnh viễn (dòng + file) |
| DELETE | `/trash` | `EmptyTrashCommand` | `{ purged }` |

### Lịch sử

| Method | Đường dẫn | Ghi chú |
|---|---|---|
| GET | `/audit?page&pageSize&entityType&action&entityId&search&dateFrom&dateTo` | `entityType`: `ENTRY` (thu + chi), `INCOME`, `EXPENSE`, `CATEGORY`; `action`: `CREATE`, `UPDATE`, `DELETE`, `RESTORE`, `PURGE`, `ATTACH` (thêm + xóa chứng từ) |

### Tỷ giá

| Method | Đường dẫn | Use case | Ghi chú |
|---|---|---|---|
| GET | `/fx` | `GetCurrentRateQuery` | `{ eurToUsd, usdToEur, date, auto, manual }` — tỷ giá tự nhập riêng hôm nay, rồi tỷ giá tự nhập tháng này, không có thì ECB |
| GET | `/fx/monthly` | `GetMonthlyRatesQuery` | `[{ month, eurToUsd }]` |
| GET | `/fx/months?from=yyyy-MM&to=yyyy-MM` | `GetRateTableQuery` | `[{ month, manual, ecb }]`, tối đa 36 tháng |
| PUT | `/fx/monthly/{yyyy-MM}` | `SetMonthlyRateCommand` | body `{ eurToUsd }` trong khoảng 0,5 – 3 |
| DELETE | `/fx/monthly/{yyyy-MM}` | `DeleteMonthlyRateCommand` | |
| GET | `/fx/daily` | `GetDailyRatesQuery` | `[{ date, eurToUsd }]` — mọi tỷ giá tự nhập riêng theo ngày |
| GET | `/fx/days?month=yyyy-MM` | `GetDayTableQuery` | `[{ date, manual, monthly, ecb, used, source }]` từng ngày của tháng; `source` = `DAILY` / `MONTHLY` / `DEFAULT` |
| PUT | `/fx/daily/{yyyy-MM-dd}` | `SetDailyRateCommand` | body `{ eurToUsd }` trong khoảng 0,5 – 3; ngày này quy đổi theo số này thay cho tỷ giá tháng |
| DELETE | `/fx/daily/{yyyy-MM-dd}` | `DeleteDailyRateCommand` | quay về tỷ giá tháng; không có → `FX_ERR_005` |

### Etsy

Mọi đường dẫn (trừ `/etsy/refresh`, `/etsy/callback`, `/etsy/autosync…`) nhận `shopId` = id shop trong app (`?shopId=` hoặc trong body của `/etsy/import`); shop không có → `SHP_ERR_001`.

| Method | Đường dẫn | Use case | Ghi chú |
|---|---|---|---|
| GET | `/etsy/status` | `GetEtsyStatusQuery` | `{ configured, keyError, connected, shopId, redirectUri, ready }` |
| GET | `/etsy/connect` | `GetEtsyAuthorizeUrlQuery` | chuyển hướng sang trang cấp quyền của Etsy |
| GET | `/etsy/callback` | `CompleteEtsyAuthorizationCommand` | Etsy gọi về; `state` mang id shop; chuyển về `/#/incomes?etsy=connected&shop={id}` |
| POST | `/etsy/disconnect` | `DisconnectEtsyCommand` | |
| GET | `/etsy/orders?from&to` | `GetEtsyOrdersQuery` | ngày `yyyy-MM-dd`, tối đa 1 năm; mỗi đơn có `imported` |
| POST | `/etsy/import` | `ImportEtsyOrdersCommand` | body `{ shopId, orders }` → `{ imported, skipped }`; đơn nhập vào thuộc shop `shopId` |
| GET | `/etsy/listings` | `GetEtsyListingsQuery` | sản phẩm đang bán / hết hàng, xếp theo lượt xem; `views`, `favorites` là tổng từ lúc đăng. Backend nhớ 10 phút và ghi lại số này làm số của hôm nay (bảng `etsy_listing_daily`). Cần quyền `listings_r` |
| GET | `/etsy/listings/views?from&to` | `GetEtsyListingViewsQuery` | ngày yyyy-MM-dd (≤ 1 năm) → `{ from, to, trackedSince, complete, views, favorites, listings: [{ listingId, views, favorites }] }`: lượt xem / yêu thích tăng thêm trong khoảng = số đã ghi ngày cuối − số đã ghi trước ngày đầu. `trackedSince` là ngày đầu tiên app ghi (null = chưa ghi); `complete = false` khi khoảng bắt đầu trước ngày đó. Số được ghi mỗi lần đọc sản phẩm và mỗi giờ cùng lượt cập nhật quảng cáo |
| GET | `/etsy/sales?from&to` | `GetEtsySalesQuery` | ngày yyyy-MM-dd (≤ 1 năm) → `{ orders, items, revenue, listings: [{ listingId, sold, orders, revenue }] }`; `revenue` (USD, trước thuế) tính như Khoản thu |
| POST | `/etsy/fees/sync?from&to` | `SyncEtsyAdsCommand` | ghi / cập nhật ngay khoản chi "Quảng cáo" của các tháng trong khoảng → `{ created, updated }`; khoản đã sửa tay, đã xóa hoặc thuộc kỳ khóa sổ thì để nguyên |
| POST | `/etsy/refresh` | `RefreshEtsyDataCommand` | bỏ dữ liệu Etsy backend đang nhớ của mọi shop (nút "Làm mới") |
| GET | `/etsy/fees?from&to` | `GetEtsyFeesQuery` | ngày yyyy-MM-dd (≤ 1 năm) → `{ rangeAds, rangeAdsUsd, currency, months: [{ month, etsyAds, offsiteAds, refunds, ads, currency, adsUsd, complete, imported, expenseId, expenseAmount, expenseCurrency, edited, deleted }], types: [{ ledgerType, description, count, amount, isAds }] }` lấy từ sổ Etsy Payments; `range*` chỉ tính đúng các ngày đã chọn, `months` là trọn các tháng có trong khoảng |
| GET | `/etsy/autosync` | `GetEtsyAutoSyncQuery` | `{ enabled, intervalMinutes, lookbackDays, lastRunAt, lastImported, totalImported, lastError, running, ready, nextRunAt, intervals }` |
| PUT | `/etsy/autosync` | `ConfigureEtsyAutoSyncCommand` | body `{ enabled, intervalMinutes }` (15, 30, 60, 360, 1440) |
| POST | `/etsy/autosync/run` | `RunEtsyAutoSyncCommand` | chạy ngay cho mọi shop đã kết nối; chưa shop nào kết nối → `ETS_ERR_001`. Mỗi lần chạy nhập đơn mới (`lastImported`, tổng các shop; lỗi từng shop ghi vào `lastError` kèm tên shop). Riêng tiền quảng cáo: hễ Etsy đã kết nối, mỗi giờ (và ngay khi bật app) backend ghi / cập nhật khoản chi "Quảng cáo" của 12 tháng gần nhất (mã `ADS-yyyy-MM`, tháng đang chạy cũng ghi); khoản đã sửa tay hoặc đã xóa thì để nguyên (`adsLastRunAt`, `lastAdsImported`, `adsError`) |

## Mã lỗi (`ErrorCodeEnum`)

| Mã | Ý nghĩa |
|---|---|
| `COM_ERR_000` | Lỗi chung / dữ liệu không hợp lệ |
| `COM_ERR_001` | Kỳ đã khóa sổ (message ghi rõ kỳ và hạn) |
| `CAT_ERR_001` … `CAT_ERR_005` | Loại: không tìm thấy, trùng tên, đang dùng, còn trong thùng rác, sai nhóm thu / chi |
| `GRP_ERR_001`, `GRP_ERR_002` | Nhóm: không tìm thấy, trùng tên |
| `LED_ERR_001` … `LED_ERR_003` | Khoản: không tìm thấy, khoản Etsy không sửa được, số tiền / % thuế sai |
| `LED_ERR_004` | Khoản chi đã kiểm tra nên đang khóa (sửa, xóa, đổi chứng từ, tiền xưởng / ship) |
| `LED_ERR_005` | Khoản chi còn thiếu thông tin, chưa đánh dấu kiểm tra được |
| `ATT_ERR_001` … `ATT_ERR_004` | Chứng từ: không tìm thấy, chưa chọn file, sai định dạng request, file không hợp lệ |
| `TRS_ERR_001` | Không có trong thùng rác |
| `FX_ERR_001` … `FX_ERR_003` | Tỷ giá: sai định dạng tháng, quá 36 tháng, không tìm thấy |
| `ETS_ERR_001`, `ETS_ERR_002` | Etsy: chưa kết nối, chưa chọn đơn |
