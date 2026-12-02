// Test nhiều shop: mỗi shop có key / token riêng, đơn và phí quảng cáo nhập đúng shop, quản lý shop, khoản thêm tay chọn shop.
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.External;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Finance.Storage;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Model.Dto.Finance.Requests;
using Fin.Service.Finance.Services;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands.Handlers;
using Fin.Service.Finance.UseCases.Shops.Commands;
using Fin.Service.Finance.UseCases.Shops.Commands.Handlers;
using Fin.Service.Finance.UseCases.Shops.Queries;
using Fin.Service.Finance.UseCases.Shops.Queries.Handlers;
using Fin.Tests.Unit.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Fin.Tests.Unit.Services
{
    /// <summary>
    /// Kiểm tra nhiều shop: đồng bộ tự động nhập đơn và phí quảng cáo của từng shop vào đúng shop, shop lỗi không chặn shop
    /// khác, lượt xem sản phẩm tách theo shop, quản lý shop (key không trả về, đổi key thì phải kết nối lại, không xóa shop
    /// còn khoản), khoản thêm tay chọn shop, đơn Etsy giữ shop khi sửa. Hôm nay trong test là 24/10/2026.
    /// </summary>
    public sealed class MultiShopTests : IDisposable
    {
        private static readonly FixedTimeProvider Today = new(new DateTime(2026, 10, 24, 10, 0, 0));

        private readonly InMemoryFinanceUnitOfWork _unitOfWork = new InMemoryFinanceUnitOfWork()
            .WithCategory(CategoryKinds.Expense, "Quảng cáo")
            .WithStatus("Hoàn thành", isDefault: true);
        private readonly FakeEtsyClient _shopA = new();
        private readonly FakeEtsyClient _shopB = new();
        private readonly long _idA;
        private readonly long _idB;
        private readonly TempHostEnvironment _host = new();
        private readonly FileEtsyShopSecretStore _secrets;

        /// <summary>Hai shop A, B (mỗi shop một Etsy client giả) và file key trong thư mục tạm.</summary>
        public MultiShopTests()
        {
            _idA = _unitOfWork.WithShop("Shop A");
            _idB = _unitOfWork.WithShop("Shop B");
            _secrets = new FileEtsyShopSecretStore(new FinanceStoragePaths(_host, Microsoft.Extensions.Options.Options.Create(new FinanceStorageOptions())));
        }

        /// <summary>Xóa thư mục tạm.</summary>
        public void Dispose() => _host.Dispose();

        /// <summary>Trạng thái đồng bộ giữ trong bộ nhớ.</summary>
        private sealed class MemoryStateStore : IEtsyAutoSyncStateStore
        {
            public EtsyAutoSyncState State { get; } = new() { Enabled = true, LookbackDays = 14 };
            /// <summary>Trả trạng thái đang giữ.</summary>
            public EtsyAutoSyncState Load() => State;
            /// <summary>Không cần lưu.</summary>
            public void Save(EtsyAutoSyncState state) { }
        }

        /// <summary>Bộ chạy đồng bộ với DI thật, shop A và B đều đã kết nối (mỗi shop client riêng), khóa sổ tắt.</summary>
        private (EtsyAutoSyncRunner Runner, MemoryStateStore Store) Runner()
        {
            var clients = new FakeEtsyClients(new FakeEtsyClient()).Add(_idA, _shopA).Add(_idB, _shopB);
            var services = new ServiceCollection()
                .AddSingleton<IFinanceUnitOfWork>(_unitOfWork)
                .AddSingleton<IEtsyClients>(clients)
                .AddSingleton<IOptionsMonitor<EtsyOptions>>(EtsyOptionsFor.Shop())
                .AddSingleton<TimeProvider>(Today)
                .AddScoped<AuditTrail>()
                .AddScoped<EtsyOrderImporter>()
                .AddScoped<EtsyAdsImporter>()
                .AddScoped<EtsyListingStats>()
                .AddSingleton(new PeriodLockPolicy(new StaticOptionsMonitor<PeriodLockOptions>(new PeriodLockOptions { Enabled = false }), Today))
                .BuildServiceProvider();
            var store = new MemoryStateStore();
            return (new EtsyAutoSyncRunner(services.GetRequiredService<IServiceScopeFactory>(), clients, store,
                EtsyOptionsFor.Shop(), Today, NullLogger<EtsyAutoSyncRunner>.Instance), store);
        }

        /// <summary>Một đơn Etsy 20 USD ngày 20/10/2026.</summary>
        private static EtsyReceipt Receipt(string id) =>
            new(id, new DateOnly(2026, 10, 20), "USD", [new EtsyReceiptItem("Lilie", 1, 1)], 20m, 0, 20m, 0, 0, "US", 0);

        // ---- Đồng bộ tự động

        /// <summary>Đơn của mỗi shop được nhập vào đúng shop đó.</summary>
        [Fact]
        public async Task Auto_sync_imports_the_orders_of_each_shop_into_that_shop()
        {
            _shopA.Receipts.Add(Receipt("A1"));
            _shopB.Receipts.AddRange([Receipt("B1"), Receipt("B2")]);
            var (runner, store) = Runner();

            await runner.RunOnceAsync(CancellationToken.None);

            Assert.Equal(_idA, _unitOfWork.Entries.Single(e => e.OrderCode == "A1").ShopId);
            Assert.All(_unitOfWork.Entries.Where(e => e.OrderCode!.StartsWith('B')), e => Assert.Equal(_idB, e.ShopId));
            Assert.Equal(3, store.State.LastImported);
            Assert.Null(store.State.LastError);
        }

        /// <summary>Một shop lỗi thì vẫn nhập đơn của shop khác; lỗi ghi kèm tên shop.</summary>
        [Fact]
        public async Task A_failing_shop_does_not_stop_the_others_and_is_named_in_the_error()
        {
            _shopA.LedgerError = new InvalidOperationException("token thiếu quyền");
            _shopB.LedgerEntries.Add(new EtsyLedgerEntry(1, new DateOnly(2026, 10, 3), "PROLIST", "Etsy Ads", -6m, "USD"));
            var (runner, store) = Runner();

            await runner.RunAdsAsync(CancellationToken.None);

            var ads = Assert.Single(_unitOfWork.Entries);
            Assert.Equal((_idB, 6m), (ads.ShopId, ads.Amount));
            Assert.StartsWith("Shop A: ", store.State.AdsError);
        }

        /// <summary>Hai shop cùng có phí quảng cáo tháng 10: mỗi shop một khoản chi riêng, chạy lại không ghi trùng.</summary>
        [Fact]
        public async Task Each_shop_has_its_own_monthly_ad_expense()
        {
            _shopA.LedgerEntries.Add(new EtsyLedgerEntry(1, new DateOnly(2026, 10, 3), "PROLIST", "Etsy Ads", -4m, "USD"));
            _shopB.LedgerEntries.Add(new EtsyLedgerEntry(2, new DateOnly(2026, 10, 5), "PROLIST", "Etsy Ads", -9m, "USD"));
            var (runner, _) = Runner();

            await runner.RunAdsAsync(CancellationToken.None);
            await runner.RunAdsAsync(CancellationToken.None);

            var ads = _unitOfWork.Entries.Where(e => e.OrderCode == "ADS-2026-10").OrderBy(e => e.ShopId).ToList();
            Assert.Equal([(_idA, 4m), (_idB, 9m)], ads.Select(e => (e.ShopId!.Value, e.Amount)));
        }

        /// <summary>Lượt xem theo khoảng chỉ tính sản phẩm của shop được hỏi.</summary>
        [Fact]
        public async Task Listing_views_are_counted_per_shop()
        {
            _unitOfWork
                .WithListingStat(1, new DateOnly(2026, 9, 30), 10, shopId: _idA)
                .WithListingStat(2, new DateOnly(2026, 9, 30), 500, shopId: _idB);
            var stats = new EtsyListingStats(_unitOfWork, Today);
            await stats.RecordAsync(_idA, [new EtsyListing(1, "Lilie", "active", "", null, 25, 0, 1, 10m, "USD")], CancellationToken.None);

            var views = await stats.GetPeriodAsync(_idA, new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 24), CancellationToken.None);

            Assert.Equal(15, views.Views);
            Assert.Equal([1L], views.Listings.Select(l => l.ListingId));
        }

        // ---- Quản lý shop

        /// <summary>Thêm shop lưu key vào file; dữ liệu trả về chỉ có 4 ký tự cuối của ApiKey, không có SharedSecret.</summary>
        [Fact]
        public async Task Creating_a_shop_stores_the_keys_in_the_file_and_never_returns_them()
        {
            var result = await new CreateShopHandler(_unitOfWork, _secrets).Handle(new CreateShopCommand
            {
                Name = " Shop C ", Color = "#2563eb", ApiKey = "abcd1234wxyz", SharedSecret = "s3cret", EtsyShopId = "555",
            }, CancellationToken.None);

            var shop = result.Data!;
            Assert.Equal(("Shop C", "#2563EB", true, false, "…wxyz", "555"), (shop.Name, shop.Color, shop.Configured, shop.Connected, shop.ApiKeyHint, shop.EtsyShopId));
            var saved = _secrets.Get(shop.Id)!;
            Assert.Equal(("abcd1234wxyz", "s3cret", "555"), (saved.ApiKey, saved.SharedSecret, saved.EtsyShopId));
            Assert.Contains("abcd1234wxyz", File.ReadAllText(Path.Combine(_host.ContentRootPath, "etsy.shops.json")));
        }

        /// <summary>Không thêm được shop trùng tên (không phân biệt hoa thường).</summary>
        [Fact]
        public async Task A_shop_name_cannot_be_used_twice()
        {
            var result = await new CreateShopHandler(_unitOfWork, _secrets).Handle(new CreateShopCommand { Name = "shop a" }, CancellationToken.None);

            Assert.Equal(nameof(ErrorCodeEnum.SHP_ERR_002), result.ErrorCode);
        }

        /// <summary>Đổi ApiKey thì token cũ bị bỏ (phải kết nối lại); để trống key thì giữ key và token.</summary>
        [Fact]
        public async Task A_new_api_key_drops_the_token_but_an_empty_one_keeps_everything()
        {
            _secrets.Update(_idA, s => (s.ApiKey, s.SharedSecret, s.Token) = ("old-key", "secret", new EtsyToken("a", "r", new DateTime(2099, 1, 1), "1")));
            var handler = new UpdateShopHandler(_unitOfWork, _secrets, new FakeEtsyClients(_shopA));

            await handler.Handle(new UpdateShopCommand { Id = _idA, Name = "Shop A1", ApiKey = "  " }, CancellationToken.None);
            Assert.Equal(("old-key", true), (_secrets.Get(_idA)!.ApiKey, _secrets.Get(_idA)!.Token is not null));

            var result = await handler.Handle(new UpdateShopCommand { Id = _idA, ApiKey = "new-key" }, CancellationToken.None);
            Assert.Equal(("new-key", "secret"), (_secrets.Get(_idA)!.ApiKey, _secrets.Get(_idA)!.SharedSecret));
            Assert.Null(_secrets.Get(_idA)!.Token);
            Assert.Equal(("Shop A1", false), (result.Data!.Name, result.Data.Connected));
        }

        /// <summary>Shop còn khoản (kể cả trong thùng rác) thì không xóa được; shop trống thì xóa và quên key.</summary>
        [Fact]
        public async Task Only_a_shop_without_entries_can_be_deleted()
        {
            _unitOfWork.WithEntry(new LedgerEntry { Kind = LedgerKinds.Income, Description = "Lily", ShopId = _idA, DeletedAt = DateTime.UtcNow });
            var clients = new FakeEtsyClients(_shopA);
            var handler = new DeleteShopHandler(_unitOfWork, clients);

            var blocked = await handler.Handle(new DeleteShopCommand { Id = _idA }, CancellationToken.None);
            var deleted = await handler.Handle(new DeleteShopCommand { Id = _idB }, CancellationToken.None);

            Assert.Equal(nameof(ErrorCodeEnum.SHP_ERR_003), blocked.ErrorCode);
            Assert.True(deleted.Succeeded);
            Assert.Equal([_idA], _unitOfWork.Shops.Where(s => s.Id != InMemoryFinanceUnitOfWork.DefaultShopId).Select(s => s.Id));
            Assert.Equal([_idB], clients.Forgotten);
        }

        /// <summary>Danh sách shop đếm số khoản chưa xóa của từng shop.</summary>
        [Fact]
        public async Task The_shop_list_counts_the_entries_in_use()
        {
            _unitOfWork.WithEntry(new LedgerEntry { Kind = LedgerKinds.Income, Description = "Lily", ShopId = _idB });
            _unitOfWork.WithEntry(new LedgerEntry { Kind = LedgerKinds.Income, Description = "Rose", ShopId = _idB, DeletedAt = DateTime.UtcNow });

            var shops = (await new GetShopsHandler(_unitOfWork, _secrets).Handle(new GetShopsQuery(), CancellationToken.None)).Data!;

            Assert.Equal((0, 1), (shops.Single(s => s.Id == _idA).Used, shops.Single(s => s.Id == _idB).Used));
        }

        // ---- Khoản thu / chi gắn shop

        /// <summary>Khoản thêm tay chọn shop có thật thì lưu shop; shop không có thì báo lỗi.</summary>
        [Fact]
        public async Task A_manual_entry_keeps_the_chosen_shop_and_rejects_an_unknown_one()
        {
            var periodLock = new PeriodLockPolicy(new StaticOptionsMonitor<PeriodLockOptions>(new PeriodLockOptions { Enabled = false }), Today);
            var handler = new CreateLedgerEntryHandler(_unitOfWork, periodLock, new AuditTrail(_unitOfWork));

            var ok = await handler.Handle(new CreateLedgerEntryCommand
            {
                Kind = LedgerKinds.Income, Payload = new LedgerEntryRequest { Date = "2026-10-12", Description = "Lily", Amount = 10m, ShopId = _idB },
            }, CancellationToken.None);
            var unknown = await handler.Handle(new CreateLedgerEntryCommand
            {
                Kind = LedgerKinds.Income, Payload = new LedgerEntryRequest { Date = "2026-10-12", Description = "Lily", Amount = 10m, ShopId = 12345 },
            }, CancellationToken.None);

            Assert.Equal(_idB, ok.Data!.ShopId);
            Assert.Equal(nameof(ErrorCodeEnum.SHP_ERR_001), unknown.ErrorCode);
        }

        /// <summary>Sửa đơn Etsy không đổi được shop; sửa khoản thêm tay thì đổi / bỏ được shop.</summary>
        [Fact]
        public async Task Editing_keeps_the_shop_of_etsy_orders_but_not_of_manual_entries()
        {
            var periodLock = new PeriodLockPolicy(new StaticOptionsMonitor<PeriodLockOptions>(new PeriodLockOptions { Enabled = false }), Today);
            var handler = new UpdateLedgerEntryHandler(_unitOfWork, periodLock, new AuditTrail(_unitOfWork));
            var etsy = new LedgerEntry { Kind = LedgerKinds.Income, Date = new DateOnly(2026, 10, 1), Description = "Lily", Source = EntrySources.Etsy, ShopId = _idA, OrderCode = "9" };
            var manual = new LedgerEntry { Kind = LedgerKinds.Income, Date = new DateOnly(2026, 10, 1), Description = "Rose", ShopId = _idA };
            _unitOfWork.WithEntry(etsy).WithEntry(manual);

            await handler.Handle(new UpdateLedgerEntryCommand
            {
                Kind = LedgerKinds.Income, Id = etsy.Id, Payload = new LedgerEntryRequest { Date = "2026-10-01", Description = "Lily", Amount = 30m, ShopId = _idB },
            }, CancellationToken.None);
            await handler.Handle(new UpdateLedgerEntryCommand
            {
                Kind = LedgerKinds.Income, Id = manual.Id, Payload = new LedgerEntryRequest { Date = "2026-10-01", Description = "Rose", Amount = 30m, ShopId = null },
            }, CancellationToken.None);

            Assert.Equal((_idA, 30m), (etsy.ShopId!.Value, etsy.Amount));
            Assert.Null(manual.ShopId);
        }

        /// <summary>Khoản thu đổi shop thì tiền xưởng / ship gắn với nó đổi theo.</summary>
        [Fact]
        public async Task Moving_an_income_to_another_shop_moves_its_linked_cost()
        {
            var periodLock = new PeriodLockPolicy(new StaticOptionsMonitor<PeriodLockOptions>(new PeriodLockOptions { Enabled = false }), Today);
            var income = new LedgerEntry { Kind = LedgerKinds.Income, Date = new DateOnly(2026, 10, 1), Description = "Rose", ShopId = _idA };
            _unitOfWork.WithEntry(income);
            var cost = new LedgerEntry { Kind = LedgerKinds.Expense, Date = new DateOnly(2026, 10, 1), Description = "Tiền xưởng · Rose", ShopId = _idA, LinkedIncomeId = income.Id, Source = EntrySources.LinkedCost };
            _unitOfWork.WithEntry(cost);

            await new UpdateLedgerEntryHandler(_unitOfWork, periodLock, new AuditTrail(_unitOfWork)).Handle(new UpdateLedgerEntryCommand
            {
                Kind = LedgerKinds.Income, Id = income.Id, Payload = new LedgerEntryRequest { Date = "2026-10-01", Description = "Rose", Amount = 30m, ShopId = _idB },
            }, CancellationToken.None);

            Assert.Equal((_idB, _idB), (income.ShopId!.Value, cost.ShopId!.Value));
        }

        // ---- Đăng nhập Etsy theo shop

        /// <summary>State của lượt đăng nhập mang id shop; state sai dạng thì không nhận.</summary>
        [Theory]
        [InlineData("12.abcDEF", 12L)]
        [InlineData("abcDEF", null)]
        [InlineData(".abc", null)]
        [InlineData("x1.abc", null)]
        public void The_login_state_tells_which_shop_it_belongs_to(string state, long? shopId)
        {
            Assert.Equal(shopId, EtsyClients.ShopIdOf(state));
        }

        /// <summary>File key đọc lại được sau khi khởi động lại (đối tượng lưu mới đọc từ file).</summary>
        [Fact]
        public void Saved_keys_survive_a_restart()
        {
            _secrets.Update(_idB, s => (s.ApiKey, s.SharedSecret) = ("k", "s"));

            var reloaded = new FileEtsyShopSecretStore(new FinanceStoragePaths(_host, Microsoft.Extensions.Options.Options.Create(new FinanceStorageOptions())));

            Assert.True(reloaded.FileExists);
            Assert.Equal([_idB], reloaded.ShopIds());
            Assert.Equal(("k", "s"), (reloaded.Get(_idB)!.ApiKey, reloaded.Get(_idB)!.SharedSecret));
        }
    }
}
