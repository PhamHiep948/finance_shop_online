// Điểm khởi động API: nạp cấu hình, đăng ký dịch vụ, gắn middleware (bắt lỗi, frontend, CORS, Swagger) và chạy.
using Fin.Presentation.Finance.Extensions;
using Fin.Presentation.Shared.Extensions;
using Fin.Presentation.Shared.Options;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình Etsy chung (địa chỉ quay về, % VAT…) nằm trong file riêng (không đưa lên git); key của từng shop nhập trên giao diện.
builder.Configuration.AddJsonFile("etsy.settings.json", optional: true, reloadOnChange: true);

var cfg = builder.Configuration;
var services = builder.Services;

// Trình duyệt gửi Origin không có dấu "/" cuối, nên bỏ "/" cuối trong cấu hình để "http://host:5500/" vẫn khớp.
var origins = (cfg.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .Select(o => o.Trim().TrimEnd('/'))
    .Where(o => o.Length > 0)
    .ToArray();
services.AddCors(o => o.AddPolicy("Frontends", p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

services.Configure<AppSettingOption>(cfg.GetSection("AppSetting"));
services.AddFinanceExtension(cfg);
services.AddControllers();
services.AddApiVersioningExtension();
services.AddSwaggerExtension();

var app = builder.Build();

// Key / token Etsy kiểu cũ (một shop) chuyển sang danh sách shop ở lần chạy đầu tiên.
await app.Services.MoveLegacyEtsyKeysAsync();

app.UseErrorHandlingMiddleware();
// API phục vụ luôn frontend HTML / JS, nên cả app chạy tại http://localhost:5000.
app.UseStaticFrontend(app.Environment, cfg["Frontend:Path"]);
app.UseRouting();
app.UseCors("Frontends");

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerExtension();
}

app.MapControllers();

await app.RunAsync();
