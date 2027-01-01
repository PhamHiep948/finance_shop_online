# Database

- Hệ quản trị: **MariaDB 10.4** (XAMPP), dùng được với MySQL 8. Chuỗi kết nối: `ConnectionStrings:Finance`.
- Một database `finance`, bảng mã `utf8mb4`.
- Schema do **EF Core migration** quản lý (`Fin.Infrastructure.Finance/Migrations`), áp dụng bằng chương trình `Fin.Migration`.

## Sơ đồ bảng

```mermaid
erDiagram
    categories {
        bigint_unsigned id PK
        varchar10 kind "INCOME | EXPENSE | SCOPE"
        varchar150 name "duy nhất theo kind"
    }
    ledger_entries {
        bigint_unsigned id PK
        varchar10 kind "INCOME | EXPENSE"
        date date
        varchar500 description
        bigint_unsigned category_id FK
        decimal amount "trước thuế, USD"
        decimal tax_percent
        decimal amount_after_tax "sau thuế, USD"
        char3 currency_code
        varchar150 order_code
        varchar30 sale_region
        varchar40 sales_channel
        int product_qty
        varchar255 payee
        varchar30 origin_scope "id phạm vi dạng chuỗi"
        varchar40 payment_method
        varchar20 source "ETSY | LINKED | null"
        bigint_unsigned linked_income_id "khoản thu sở hữu tiền xưởng / ship"
        bigint_unsigned status_id FK "trạng thái đơn, chỉ khoản thu"
        datetime checked_at "lúc đánh dấu đã kiểm tra, chỉ khoản chi"
        bigint_unsigned shop_id FK "shop của khoản, null = không thuộc shop"
        json details
        datetime created_at
        datetime updated_at
        datetime deleted_at "khác null = trong thùng rác"
    }
    attachments {
        bigint_unsigned id PK
        bigint_unsigned entry_id FK "ON DELETE CASCADE"
        varchar255 original_name
        varchar100 stored_name
        varchar150 content_type
        bigint size_bytes
        datetime created_at
    }
    audit_logs {
        bigint_unsigned id PK
        varchar20 entity_type
        bigint_unsigned entity_id
        varchar20 action
        varchar500 label
        varchar500 detail
        json changes
        datetime created_at
    }
    fx_monthly {
        char7 month PK "yyyy-MM"
        decimal eur_to_usd
        datetime updated_at
    }
    fx_daily {
        date date PK "thay tỷ giá tháng cho riêng ngày này"
        decimal eur_to_usd
        datetime updated_at
    }
    category_groups {
        bigint_unsigned id PK
        varchar150 name "duy nhất"
        text category_ids "1,2,3"
        datetime created_at
    }
    order_statuses {
        bigint_unsigned id PK
        varchar150 name "duy nhất"
        char7 color "#RRGGBB"
        tinyint is_default "đúng một dòng = 1"
    }
    shops {
        bigint_unsigned id PK
        varchar150 name "duy nhất"
        char7 color "#RRGGBB"
    }
    categories ||--o{ ledger_entries : category_id
    order_statuses ||--o{ ledger_entries : status_id
    shops ||--o{ ledger_entries : shop_id
    ledger_entries ||--o{ attachments : entry_id
    ledger_entries ||--o{ ledger_entries : linked_income_id
```

Chỉ mục: `idx_kind_date (kind, date)`, `idx_linked_income`, `idx_attachment_entry`, `idx_audit_created`, `idx_audit_entity (entity_type, entity_id)`, `idx_etsy_listing_daily_shop_date (shop_id, date)`, duy nhất `uq_kind_name`, `uq_group_name`, `uq_status_name`, `uq_shop_name`.

Key app Etsy và token đăng nhập của từng shop **không** nằm trong database mà trong file `backend/Host/Fin.Host.Api/etsy.shops.json` (không đưa lên git), nên file sao lưu database không chứa thông tin bí mật. Bảng `etsy_listing_daily` có thêm cột `shop_id` (lượt xem sản phẩm tính theo từng shop).

## Migration

| Migration | Nội dung |
|---|---|
| `InitialSchema` | Đúng cấu trúc database do backend cũ tạo (6 bảng) |
| `AddLinkedIncomeId` | Thêm cột `linked_income_id` + chỉ mục; chuyển giá trị `linkedIncomeId` cũ từ JSON `details` sang cột |
| `AddTranslationPages` | Thêm cột `pages` (varchar 500, được trống) vào bảng `translations`: các trang web đã hiện chữ cần dịch |
| `AddOrderStatuses` | Bảng `order_statuses` và cột `ledger_entries.status_id`; lần chạy đầu tạo sẵn 4 trạng thái, khoản thu cũ nhận trạng thái mặc định |
| `AddShops` | Bảng `shops`, cột `shop_id` của `ledger_entries` và `etsy_listing_daily`; dữ liệu Etsy cũ (đơn, phí quảng cáo, lượt xem, tiền xưởng / ship của đơn) được gán cho shop đầu tiên ("Shop Etsy" nếu chưa có shop) |
| `AddExpenseCheck` | Thêm cột `checked_at` (datetime, được trống) vào `ledger_entries`: khoản chi đã kiểm tra và đang khóa |

### Chạy (tạo mới hoặc nâng cấp)

```bash
cd backend
dotnet run --project Migrations/Fin.Migration
```

Runner làm theo thứ tự:

1. **Nhận diện database cũ:** có bảng `ledger_entries` nhưng chưa có lịch sử EF → bổ sung các bảng / cột backend cũ có thể còn thiếu (`audit_logs`, `attachments`, `fx_monthly`, `category_groups`, cột `source`), rồi ghi `InitialSchema` là đã chạy. **Không xóa, không tạo lại bảng, dữ liệu giữ nguyên.**
2. Áp dụng các migration còn thiếu.
3. Nạp dữ liệu mặc định nếu còn trống: loại thu (Bán hàng = id 1, Thu khác), 10 loại chi, 2 phạm vi (Nội địa, Quốc tế), 4 trạng thái đơn (Chờ xử lý, Đang làm, Đã gửi hàng, Hoàn thành = mặc định); đổi giá trị phạm vi kiểu cũ `DOMESTIC` / `INTERNATIONAL` sang id phạm vi; khoản thu chưa có trạng thái nhận trạng thái mặc định.

Chạy lại bao nhiêu lần cũng được; lần sau báo `Pending migrations for FinanceContext: 0`.

### Thêm migration mới

```bash
cd backend
dotnet tool restore
dotnet ef migrations add <TenThayDoi> --project Modules/Finance/Fin.Infrastructure.Finance --startup-project Migrations/Fin.Migration --context FinanceContext --output-dir Migrations
dotnet run --project Migrations/Fin.Migration
```

- Đặt tên theo thay đổi (`AddInvoiceDateColumn`), mỗi thay đổi một migration.
- Không sửa tay phần EF sinh ra; chỉ thêm `migrationBuilder.Sql(...)` khi cần chuyển dữ liệu.
- Không gọi `Migrate()` / `EnsureCreated()` trong API.

## Sao lưu

```bash
D:\xampp\mysql\bin\mysqldump.exe -h127.0.0.1 -P3307 -uroot finance > finance_backup.sql
```

Nên sao lưu trước khi chạy migration trên dữ liệu thật.
