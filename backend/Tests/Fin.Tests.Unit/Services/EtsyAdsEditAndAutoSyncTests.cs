// Test sửa tay đơn / phí quảng cáo Etsy và đồng bộ phí quảng cáo tự động mỗi giờ.
using System.Text.Json;
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;
using Fin.Infrastructure.Finance.Options;
using Fin.Model.Dto.Finance.Requests;
using Fin.Service.Finance.Services;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands.Handlers;
using Fin.Tests.Unit.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Fin.Tests.Unit.Services
{
    /// <summary>
    /// Kiểm tra sửa tay khoản Etsy và lượt cập nhật phí quảng cáo tự động. Hôm nay trong test là 24/10/2026.
    /// </summary>
    public sealed class EtsyAdsEditAndAutoSyncTests
    {
        private static readonly FixedTimeProvider Today = new(new DateTime(2026, 10, 24, 10, 0, 0));

        private readonly InMemoryFinanceUnitOfWork _unitOfWork = new InMemoryFinanceUnitOfWork()
            .WithCategory(CategoryKinds.Expense, "Quảng cáo")
            .WithCategory(CategoryKinds.Income, "Bán hàng");

        private readonly FakeEtsyClient _etsy = new();

        private long AdsCategory => _unitOfWork.Categories.Single(c => c.Name == "Quảng cáo").Id;

        /// <summary>Tạo bộ nhập phí quảng cáo (tắt khóa sổ).</summary>
        private EtsyAdsImporter Importer() =>
            new(_unitOfWork, new FakeEtsyClients(_etsy), new AuditTrail(_unitOfWork), EtsyOptionsFor.Shop(), Today, PeriodLockOff());

        /// <summary>Quy tắc khóa sổ đang tắt.</summary>
        private static PeriodLockPolicy PeriodLockOff() =>
            new(new StaticOptionsMonitor<PeriodLockOptions>(new PeriodLockOptions { Enabled = false }), Today);

        /// <summary>Thêm sẵn khoản chi quảng cáo tháng 09/2026 là 8 USD, như Etsy đã ghi.</summary>
        private LedgerEntry SeedAdsEntry()
        {
            var entry = new LedgerEntry
            {
                Kind = LedgerKinds.Expense, Date = new DateOnly(2026, 9, 30), Description = "Quảng cáo Etsy tháng 09/2026",
                CategoryId = AdsCategory, OrderCode = "ADS-2026-09", SalesChannel = SalesValues.ChannelEtsy, Payee = "Etsy",
                Source = EntrySources.Etsy, ShopId = InMemoryFinanceUnitOfWork.DefaultShopId, Details = new LedgerDetails { ReferenceCode = "ADS-2026-09", EtsyAmount = 8m },
            };
            entry.SetAmounts(8m, 0);
            _unitOfWork.WithEntry(entry);
            return entry;
        }

        /// <summary>Gọi handler sửa khoản (tắt khóa sổ).</summary>
        private async Task<Fin.Infrastructure.Shared.Wrappers.Response<Fin.Model.Dto.Finance.Responses.LedgerEntryResponse>> UpdateAsync(LedgerEntry entry, LedgerEntryRequest payload)
        {
            var periodLock = new PeriodLockPolicy(new StaticOptionsMonitor<PeriodLockOptions>(new PeriodLockOptions { Enabled = false }), Today);
            return await new UpdateLedgerEntryHandler(_unitOfWork, periodLock, new AuditTrail(_unitOfWork))
                .Handle(new UpdateLedgerEntryCommand { Kind = entry.Kind, Id = entry.Id, Payload = payload }, CancellationToken.None);
        }

        // ---- Đổi loại tiền của đơn Etsy

        /// <summary>Đơn Etsy đổi được loại tiền lưu, các số giữ nguyên, tên không đổi.</summary>
        [Fact]
        public async Task An_etsy_order_can_switch_its_stored_currency_keeping_the_numbers()
        {
            var order = new LedgerEntry
            {
                Kind = LedgerKinds.Income, Date = new DateOnly(2026, 9, 12), Description = "Lilie", OrderCode = "4136894034",
                SalesChannel = SalesValues.ChannelEtsy, Source = EntrySources.Etsy, ShopId = InMemoryFinanceUnitOfWork.DefaultShopId, CurrencyCode = "USD",
            };
            order.SetAmounts(21.88m, 19m, 26.04m);
            _unitOfWork.WithEntry(order);

            var result = await UpdateAsync(order, new LedgerEntryRequest
            {
                Date = "2026-09-12", Description = "Đổi tên không được", Amount = 21.88m, TaxPercent = 19m, CurrencyCode = "EUR",
            });

            Assert.True(result.Succeeded);
            Assert.Equal(("EUR", 21.88m, 26.04m, "Lilie"), (order.CurrencyCode, order.Amount, order.AmountAfterTax, order.Description));
        }

        /// <summary>Đơn Etsy sửa được số tiền, nhưng tên, ngày, mã đơn, mã tham chiếu và ghi chú vẫn như Etsy.</summary>
        [Fact]
        public async Task The_amounts_of_an_etsy_order_can_be_corrected_but_not_its_name_or_date()
        {
            var order = new LedgerEntry
            {
                Kind = LedgerKinds.Income, Date = new DateOnly(2026, 9, 12), Description = "Lilie", OrderCode = "4136894034",
                SalesChannel = SalesValues.ChannelEtsy, Source = EntrySources.Etsy, ShopId = InMemoryFinanceUnitOfWork.DefaultShopId, CurrencyCode = "EUR",
                Details = new LedgerDetails { ReferenceCode = "ETSY-4136894034", Note = "Nhập từ Etsy (DE, EUR)." },
            };
            order.SetAmounts(21.88m, 19m, 26.04m);
            _unitOfWork.WithEntry(order);

            var result = await UpdateAsync(order, new LedgerEntryRequest
            {
                Date = "2026-01-01", Description = "Đổi tên", Amount = 20m, TaxPercent = 19m, CurrencyCode = "EUR",
                ItemTotal = 25m, ShippingAmount = 3.8m, Note = "Không đổi được",
            });

            Assert.True(result.Succeeded);
            Assert.Equal((20m, 23.8m, 25m, 3.8m), (order.Amount, order.AmountAfterTax, order.Details.ItemTotal, order.Details.ShippingAmount));
            Assert.Equal(("Lilie", new DateOnly(2026, 9, 12), "4136894034"), (order.Description, order.Date, order.OrderCode));
            Assert.Equal(("ETSY-4136894034", "Nhập từ Etsy (DE, EUR)."), (order.Details.ReferenceCode, order.Details.Note));
        }

        // ---- Sửa khoản quảng cáo Etsy

        /// <summary>Khoản chi quảng cáo Etsy sửa được như khoản chi tay (form không gửi mã tháng hay kênh bán).</summary>
        [Fact]
        public async Task The_amount_of_an_etsy_ad_expense_can_be_corrected()
        {
            var entry = SeedAdsEntry();

            var result = await UpdateAsync(entry, new LedgerEntryRequest
            {
                Date = "2026-09-30", Description = "Quảng cáo Etsy tháng 09/2026 (đã trừ hoàn phí)", CategoryId = AdsCategory,
                Amount = 9.5m, TaxPercent = 19m, Payee = "Etsy", Note = "Sửa theo sao kê",
            });

            Assert.True(result.Succeeded, result.Message);
            Assert.Equal((9.5m, 19m, 11.31m), (entry.Amount, entry.TaxPercent, entry.AmountAfterTax));
            Assert.Equal("Quảng cáo Etsy tháng 09/2026 (đã trừ hoàn phí)", entry.Description);
            Assert.Equal("Sửa theo sao kê", entry.Details.Note);
        }

        /// <summary>
        /// Sửa xong vẫn giữ mã tháng và kênh Etsy nên tháng đó không bị nhập lại; số đã sửa được giữ dù Etsy báo 8.
        /// </summary>
        [Fact]
        public async Task Editing_keeps_the_etsy_identity_so_the_month_is_not_imported_again()
        {
            var entry = SeedAdsEntry();

            await UpdateAsync(entry, new LedgerEntryRequest { Date = "2026-09-30", Description = "QC", CategoryId = AdsCategory, Amount = 9.5m });

            Assert.Equal(("ADS-2026-09", SalesValues.ChannelEtsy, EntrySources.Etsy), (entry.OrderCode, entry.SalesChannel, entry.Source));
            _etsy.LedgerEntries.Add(new EtsyLedgerEntry(1, new DateOnly(2026, 9, 3), "PROLIST", "Etsy Ads", -8m, "USD"));
            var again = await Importer().SyncAsync(InMemoryFinanceUnitOfWork.DefaultShopId, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 1), "test", CancellationToken.None);
            Assert.Equal((0, 0), (again.Created, again.Updated));
            Assert.Single(_unitOfWork.Entries, e => e.OrderCode == "ADS-2026-09");
            Assert.Equal(9.5m, entry.Amount);
        }

        /// <summary>Lịch sử giữ số Etsy ban đầu và số đã sửa (lịch sử lưu giá trị dạng chữ).</summary>
        [Fact]
        public async Task The_history_keeps_the_original_etsy_amount()
        {
            var entry = SeedAdsEntry();

            await UpdateAsync(entry, new LedgerEntryRequest { Date = "2026-09-30", Description = entry.Description, CategoryId = AdsCategory, Amount = 9.5m });

            var log = Assert.Single(_unitOfWork.AuditLogs);
            Assert.Equal(AuditActions.Update, log.Action);
            using var changes = JsonDocument.Parse(log.Changes!);
            var amount = changes.RootElement.GetProperty("amount");
            Assert.Equal(8m, decimal.Parse(amount.GetProperty("from").GetString()!, System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(9.5m, decimal.Parse(amount.GetProperty("to").GetString()!, System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Đơn Etsy nhận nhóm sản phẩm nhưng giữ nguyên tên.</summary>
        [Fact]
        public async Task An_etsy_order_takes_its_product_group_but_keeps_its_name()
        {
            var order = new LedgerEntry
            {
                Kind = LedgerKinds.Income, Date = new DateOnly(2026, 9, 3), Description = "Lilie", OrderCode = "4136894034",
                SalesChannel = SalesValues.ChannelEtsy, Source = EntrySources.Etsy, ShopId = InMemoryFinanceUnitOfWork.DefaultShopId,
            };
            order.SetAmounts(20m, 0);
            _unitOfWork.WithEntry(order);
            var group = _unitOfWork.Categories.Single(c => c.Name == "Bán hàng").Id;

            await UpdateAsync(order, new LedgerEntryRequest { Date = "2026-09-03", Description = "Đổi tên", CategoryId = group, Amount = 20m });

            Assert.Equal((group, 20m, "Lilie"), (order.CategoryId, order.Amount, order.Description));
        }

        // ---- Đồng bộ tự động nhập phí quảng cáo

        /// <summary>Nơi lưu trạng thái đồng bộ trong bộ nhớ (không ghi file).</summary>
        private sealed class MemoryStateStore : IEtsyAutoSyncStateStore
        {
            public EtsyAutoSyncState State { get; } = new() { Enabled = true, LookbackDays = 14 };
            /// <summary>Trả trạng thái đang giữ.</summary>
            public EtsyAutoSyncState Load() => State;
            /// <summary>Không cần lưu: trạng thái đã nằm trong bộ nhớ.</summary>
            public void Save(EtsyAutoSyncState state) { }
        }

        /// <summary>
        /// Tạo bộ chạy đồng bộ với DI thật (unit of work giả, Etsy giả, khóa sổ tắt), có thể nạp trạng thái đã lưu trước đó.
        /// </summary>
        private (EtsyAutoSyncRunner Runner, MemoryStateStore Store) Runner(MemoryStateStore? savedState = null)
        {
            var services = new ServiceCollection()
                .AddSingleton<IFinanceUnitOfWork>(_unitOfWork)
                .AddSingleton<IEtsyClients>(new FakeEtsyClients(_etsy))
                .AddSingleton<IOptionsMonitor<EtsyOptions>>(EtsyOptionsFor.Shop())
                .AddSingleton<TimeProvider>(Today)
                .AddScoped<AuditTrail>()
                .AddScoped<EtsyOrderImporter>()
                .AddScoped<EtsyAdsImporter>()
                .AddScoped<EtsyListingStats>()
                .AddSingleton(PeriodLockOff())
                .BuildServiceProvider();
            var store = savedState ?? new MemoryStateStore();
            var runner = new EtsyAutoSyncRunner(services.GetRequiredService<IServiceScopeFactory>(), services.GetRequiredService<IEtsyClients>(), store,
                EtsyOptionsFor.Shop(), Today, NullLogger<EtsyAutoSyncRunner>.Instance);
            return (runner, store);
        }

        /// <summary>Chuẩn bị một đơn Etsy và phí quảng cáo tháng 8, 9 và tháng 10 đang chạy.</summary>
        private void SeedEtsy()
        {
            _etsy.Receipts.Add(new EtsyReceipt("5001", new DateOnly(2026, 10, 20), "USD", [new EtsyReceiptItem("Lilie", 1, 1)], 20m, 0, 20m, 0, 0, "US", 0));
            _etsy.LedgerEntries.AddRange([
                new EtsyLedgerEntry(1, new DateOnly(2026, 8, 3), "PROLIST", "Etsy Ads", -4m, "USD"),
                new EtsyLedgerEntry(2, new DateOnly(2026, 9, 3), "PROLIST", "Etsy Ads", -7m, "USD"),
                new EtsyLedgerEntry(3, new DateOnly(2026, 10, 3), "PROLIST", "Etsy Ads", -2m, "USD"),
            ]);
        }

        /// <summary>
        /// Khoản đã sửa tay giữ nguyên qua lượt cập nhật tự động sau đó (form không gửi số Etsy đã ghi nhớ nhưng số đó vẫn được giữ).
        /// </summary>
        [Fact]
        public async Task Editing_by_hand_survives_the_next_automatic_update()
        {
            var entry = SeedAdsEntry();
            await UpdateAsync(entry, new LedgerEntryRequest { Date = "2026-09-30", Description = entry.Description, CategoryId = AdsCategory, Amount = 9.5m });
            Assert.Equal(8m, entry.Details.EtsyAmount);

            _etsy.LedgerEntries.Add(new EtsyLedgerEntry(1, new DateOnly(2026, 9, 3), "PROLIST", "Etsy Ads", -12m, "USD"));
            var (runner, _) = Runner();
            await runner.RunAdsAsync(CancellationToken.None);

            Assert.Equal(9.5m, entry.Amount);
        }

        /// <summary>
        /// Lượt mỗi giờ vẫn ghi / cập nhật phí quảng cáo dù tắt đồng bộ đơn: tháng 8, 9 và tháng 10 đang chạy, mỗi tháng một
        /// khoản chi; hỏi sao kê 12 tháng tính đến tháng đang chạy.
        /// </summary>
        [Fact]
        public async Task The_hourly_run_writes_and_updates_ad_spend_even_with_order_sync_off()
        {
            SeedEtsy();
            var (runner, store) = Runner();
            store.State.Enabled = false;

            Assert.True(runner.IsAdsDue());
            await runner.RunAdsAsync(CancellationToken.None);

            Assert.Equal((3, (string?)null), (store.State.LastAdsImported, store.State.AdsError));
            Assert.Equal([4m, 7m, 2m], new[] { "ADS-2026-08", "ADS-2026-09", "ADS-2026-10" }.Select(c => _unitOfWork.Entries.Single(e => e.OrderCode == c).Amount));
            Assert.Equal((new DateOnly(2025, 11, 1), new DateOnly(2026, 10, 31)), Assert.Single(_etsy.LedgerRanges));
            Assert.Equal(3, runner.Status().LastAdsImported);
        }

        /// <summary>Giờ sau có phí mới của tháng đang chạy thì khoản chi được cập nhật.</summary>
        [Fact]
        public async Task The_next_hour_brings_new_charges_of_the_running_month()
        {
            SeedEtsy();
            var (runner, store) = Runner();
            await runner.RunAdsAsync(CancellationToken.None);
            Assert.False(runner.IsAdsDue());

            _etsy.LedgerEntries.Add(new EtsyLedgerEntry(4, new DateOnly(2026, 10, 20), "PROLIST", "Etsy Ads", -5m, "USD"));
            store.State.AdsLastRunAt = store.State.AdsLastRunAt!.Value.AddHours(-1);
            Assert.True(runner.IsAdsDue());
            await runner.RunAdsAsync(CancellationToken.None);

            Assert.Equal(1, store.State.LastAdsImported);
            Assert.Equal(7m, _unitOfWork.Entries.Single(e => e.OrderCode == "ADS-2026-10").Amount);
        }

        /// <summary>Lỗi được báo lại trong trạng thái và chỉ thử lại sau 1 giờ.</summary>
        [Fact]
        public async Task A_failure_is_reported_and_retried_an_hour_later()
        {
            SeedEtsy();
            _etsy.LedgerError = new EtsyException("Etsy không cho đọc sổ thu chi Etsy Payments của shop 777");
            var (runner, store) = Runner();

            await runner.RunAdsAsync(CancellationToken.None);

            Assert.Contains("Etsy Payments", store.State.AdsError);
            Assert.Empty(_unitOfWork.Entries);
            Assert.False(runner.IsAdsDue());
            store.State.AdsLastRunAt = store.State.AdsLastRunAt!.Value.AddHours(-1);
            Assert.True(runner.IsAdsDue());
        }

        /// <summary>
        /// Sau khi khởi động lại thì kiểm tra phí quảng cáo ngay: trạng thái lưu từ lượt trước (5 phút trước) được bộ chạy mới
        /// đọc lại mà vẫn chạy.
        /// </summary>
        [Fact]
        public async Task After_a_restart_the_ad_spend_is_checked_at_once()
        {
            SeedEtsy();
            var saved = new MemoryStateStore();
            saved.State.AdsError = "Table 'finance.fx_daily' doesn't exist";
            saved.State.AdsLastRunAt = new DateTime(2026, 10, 24, 9, 55, 0);

            var (runner, store) = Runner(saved);

            Assert.True(runner.IsAdsDue());
            await runner.RunAdsAsync(CancellationToken.None);
            Assert.Null(store.State.AdsError);
            Assert.Equal(3, _unitOfWork.Entries.Count);
        }

        /// <summary>Lượt đồng bộ đơn không còn ghi phí quảng cáo.</summary>
        [Fact]
        public async Task The_order_sync_no_longer_writes_ad_spend()
        {
            SeedEtsy();
            var (runner, store) = Runner();

            await runner.RunOnceAsync(CancellationToken.None);

            Assert.Equal(1, store.State.LastImported);
            Assert.Single(_unitOfWork.Entries);
            Assert.Equal(LedgerKinds.Income, _unitOfWork.Entries[0].Kind);
            Assert.Empty(_etsy.LedgerRanges);
        }
    }
}
