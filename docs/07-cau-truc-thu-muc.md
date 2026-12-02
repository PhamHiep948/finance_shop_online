# Cấu trúc thư mục

```text
finance_shop_etsy/
├── backend/                               # API ASP.NET Core 9 — Clean Architecture
│   ├── Fin.Finance.sln
│   ├── Directory.Build.props              # net9.0, nullable, analyzer chặn API cấm
│   ├── Directory.Packages.props           # Central Package Management: version gói đặt ở đây
│   ├── BannedSymbols.txt                  # DateTime.Now / .Result / new HttpClient() → build lỗi
│   ├── global.json · .config/dotnet-tools.json (dotnet-ef 9)
│   ├── BuildingBlocks/                    # Code dùng chung, KHÔNG tham chiếu module
│   │   ├── Fin.Domain.Shared/             # BaseEntity, IEntity
│   │   ├── Fin.Infrastructure.Shared/     # Response<T>, PagedResult, ErrorCodeEnum, exception, ValidationBehavior
│   │   ├── Fin.UnitOfWork/                # IUnitOfWork, BaseUnitOfWork (EF Core, transaction)
│   │   └── Fin.Presentation.Shared/       # BaseApiController, ErrorHandlerMiddleware, versioning, Swagger, phục vụ frontend
│   ├── Modules/Finance/                   # Module nghiệp vụ duy nhất
│   │   ├── Fin.Domain.Finance/            # Entities, Constants — không phụ thuộc gì
│   │   ├── Fin.Model.Dto.Finance/         # Requests / Responses (hợp đồng JSON với frontend)
│   │   ├── Fin.Infrastructure.Finance/    # FinanceContext, Configurations, Migrations, Repositories,
│   │   │                                  # UnitOfWorks, Storage (file), External (Etsy, ECB), Seed, Options
│   │   ├── Fin.Service.Finance/           # UseCases/{Tính năng}/{Commands|Queries}/Handlers + Validators,
│   │   │                                  # Services (quy tắc dùng chung), Workers (tác vụ nền)
│   │   └── Fin.Presentation.Finance/      # Controllers/v1, Extensions (đăng ký DI cả module)
│   ├── Host/Fin.Host.Api/                 # Program.cs, appsettings.json, cổng 5000
│   │   ├── etsy.settings.example.json     # mẫu key Etsy → chép thành etsy.settings.json (không đưa lên git)
│   │   └── uploads/ · etsy.tokens.json · etsy.autosync.json   # dữ liệu chạy, không đưa lên git
│   ├── Migrations/Fin.Migration/          # Chương trình tạo / nâng cấp database + nạp dữ liệu mặc định
│   └── Tests/Fin.Tests.Unit/              # xUnit: quy tắc nghiệp vụ
├── frontend/                              # Giao diện HTML / CSS / JS thuần (không cần build)
│   ├── index.html                         # nạp các file CSS theo đúng thứ tự dưới đây
│   ├── css/                               # chia theo component; thứ tự nạp: base → layout → components → pages → themes
│   │   ├── base/                          # tokens (biến + quy ước mốc màn hình) · reset (thẻ HTML) · utilities
│   │   ├── layout/shell.css               # khung app: thanh bên, thanh trên cùng, vùng làm việc
│   │   ├── components/                    # button · form · table · badge · card · tabs · toolbar · modal · drawer
│   │   │                                  # attachment · toast · shop — dùng chung cho mọi trang
│   │   ├── pages/                         # dashboard · records · reports · fx · etsy-stats · history · trash · translations
│   │   └── themes/dark.css                # giao diện tối, nạp cuối cùng
│   └── js/
│       ├── api.js                         # gọi API, tự lấy "data" trong Response<T>
│       ├── store.js · format.js · icons.js · app.js
│       └── pages/                         # dashboard, records (thu / chi), reports, report-export, fx, history, trash
├── database/                              # Script SQL thời backend cũ (tham khảo; nay dùng Fin.Migration)
└── docs/                                  # Tài liệu này
```

## Quy tắc phụ thuộc giữa các project

```mermaid
flowchart TD
    Host[Fin.Host.Api] --> Pres[Fin.Presentation.Finance]
    Host --> PresShared[Fin.Presentation.Shared]
    Pres --> Svc[Fin.Service.Finance]
    Pres --> PresShared
    Svc --> Infra[Fin.Infrastructure.Finance]
    Svc --> Dto[Fin.Model.Dto.Finance]
    Infra --> Dto
    Infra --> Domain[Fin.Domain.Finance]
    Infra --> InfraShared[Fin.Infrastructure.Shared]
    Infra --> UoW[Fin.UnitOfWork]
    Dto --> Domain
    Domain --> DomainShared[Fin.Domain.Shared]
    PresShared --> InfraShared
    InfraShared --> DomainShared
    Mig[Fin.Migration] --> Infra
    Tests[Fin.Tests.Unit] --> Svc
```

- `Domain` không biết EF, HTTP hay MySQL.
- `BuildingBlocks` không tham chiếu `Modules`.
- Chỉ `Fin.Migration` được tạo / sửa bảng; API không tự migrate khi khởi động.

## Quy tắc CSS giao diện

- Mỗi component một file trong `frontend/css/components/`; luật chỉ dùng cho một trang để ở `frontend/css/pages/`. Thêm file mới thì thêm thẻ `<link>` vào `index.html` đúng nhóm (thứ tự nạp quyết định luật nào thắng).
- Mốc màn hình cố định (chỉ dùng `max-width` với các số này): **1200px** laptop nhỏ · **900px** máy tính bảng · **640px** điện thoại · **480px** điện thoại nhỏ. Trên 1200px là bố cục đầy đủ.
- Chống vỡ khung: không có thanh cuộn ngang cả trang ở mọi cỡ từ 360px đến 1920px; bảng rộng cuộn ngang trong khung của nó; phần tử con của flex / grid có `min-width: 0`; chữ dài xuống dòng hoặc cắt "…".
- Giao diện tối viết trong `themes/dark.css` với tiền tố `html[data-theme="dark"]`.
