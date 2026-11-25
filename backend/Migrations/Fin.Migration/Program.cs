// Chương trình cập nhật database: chạy migration và tạo dữ liệu mặc định (chạy trước khi chạy API lần đầu / sau khi cập nhật code).
using Fin.Infrastructure.Finance;
using Fin.Migration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// appsettings*.json được chép cạnh file chạy; dùng thư mục đó để "dotnet run --project" chạy được từ bất kỳ đâu.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });
builder.Services.AddFinanceInfrastructure(builder.Configuration);
builder.Services.AddScoped<MigrationRunner>();

using var host = builder.Build();
using var scope = host.Services.CreateScope();
return await scope.ServiceProvider.GetRequiredService<MigrationRunner>().RunAsync(CancellationToken.None);
