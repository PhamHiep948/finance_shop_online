// Test chức năng dịch giao diện (gom chữ, lưu, xóa, kiểm tra dữ liệu).
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using Fin.Service.Finance.UseCases.Translations.Commands;
using Fin.Service.Finance.UseCases.Translations.Commands.Handlers;
using Fin.Service.Finance.UseCases.Translations.Queries;
using Fin.Service.Finance.UseCases.Translations.Queries.Handlers;
using Fin.Service.Finance.UseCases.Translations.Validators;
using Fin.Tests.Unit.Support;

namespace Fin.Tests.Unit.Services
{
    /// <summary>Kiểm tra các handler và validator của từ điển dịch.</summary>
    public sealed class TranslationsTests
    {
        /// <summary>Gọi handler lưu bản dịch.</summary>
        private static async Task<List<TranslationResponse>> SaveAsync(InMemoryTranslationUnitOfWork unitOfWork, params TranslationRequest[] items)
        {
            var result = await new SaveTranslationsHandler(unitOfWork, new AuditTrail(unitOfWork))
                .Handle(new SaveTranslationsCommand { Items = [.. items] }, CancellationToken.None);
            Assert.True(result.Succeeded);
            return result.Data!;
        }

        /// <summary>Gọi handler gom chữ mới; trả về số chữ đã thêm.</summary>
        private static async Task<int> DiscoverAsync(InMemoryTranslationUnitOfWork unitOfWork, params string[] sources)
        {
            var result = await new DiscoverTranslationsHandler(unitOfWork)
                .Handle(new DiscoverTranslationsCommand { Sources = [.. sources] }, CancellationToken.None);
            Assert.True(result.Succeeded);
            return result.Data!.Added;
        }

        /// <summary>Chuẩn hóa chữ: bỏ khoảng trắng hai đầu, gộp khoảng trắng giữa.</summary>
        [Fact]
        public void Normalize_trims_and_collapses_whitespace()
        {
            Assert.Equal("Tổng cộng", Translation.Normalize("  Tổng \n  cộng "));
            Assert.Equal(string.Empty, Translation.Normalize(null));
        }

        /// <summary>Mã SHA-256 cố định cho cùng chữ và khác nhau giữa các chữ.</summary>
        [Fact]
        public void Hash_is_stable_and_differs_per_source()
        {
            Assert.Equal(Translation.HashOf("Khoản thu"), Translation.HashOf("Khoản thu"));
            Assert.NotEqual(Translation.HashOf("Khoản thu"), Translation.HashOf("Khoản chi"));
            Assert.Equal(64, Translation.HashOf("Khoản thu").Length);
        }

        /// <summary>Gom chữ chỉ thêm chữ chưa có, ở trạng thái chưa dịch.</summary>
        [Fact]
        public async Task Discover_adds_only_new_sources_untranslated()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Khoản thu", "Einnahmen");

            var added = await DiscoverAsync(unitOfWork, "Khoản thu", " Khoản  chi ", "Khoản chi", "", "Trang {0} / {1}");

            Assert.Equal(2, added);
            Assert.Equal(["Khoản chi", "Khoản thu", "Trang {0} / {1}"], unitOfWork.Rows.Select(x => x.Source).Order(StringComparer.Ordinal).ToArray());
            Assert.Equal("Einnahmen", unitOfWork.Rows.Single(x => x.Source == "Khoản thu").De);
            Assert.Null(unitOfWork.Rows.Single(x => x.Source == "Khoản chi").De);
        }

        /// <summary>Không có chữ mới thì không lưu gì.</summary>
        [Fact]
        public async Task Discover_with_nothing_new_does_not_commit()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Khoản thu");

            Assert.Equal(0, await DiscoverAsync(unitOfWork, "Khoản thu"));
            Assert.Equal(0, unitOfWork.Commits);
        }

        /// <summary>Lưu bản dịch đã bỏ khoảng trắng; bản dịch trống lưu là NULL.</summary>
        [Fact]
        public async Task Save_sets_translation_trimmed_and_blank_as_null()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Khoản thu");
            unitOfWork.Seed("Khoản chi", "Ausgaben");

            var saved = await SaveAsync(unitOfWork,
                new TranslationRequest { Source = "Khoản thu", De = "  Einnahmen " },
                new TranslationRequest { Source = "Khoản chi", De = "   " });

            Assert.Equal("Einnahmen", saved.Single(x => x.Source == "Khoản thu").De);
            Assert.Null(saved.Single(x => x.Source == "Khoản chi").De);
        }

        /// <summary>Lưu bản dịch của chữ chưa có thì thêm dòng mới.</summary>
        [Fact]
        public async Task Save_adds_a_source_not_stored_yet()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();

            var saved = await SaveAsync(unitOfWork, new TranslationRequest { Source = " Báo  cáo ", De = "Bericht" });

            var row = Assert.Single(saved);
            Assert.Equal("Báo cáo", row.Source);
            Assert.Equal("Bericht", row.De);
        }

        /// <summary>Đánh dấu / bỏ đánh dấu "bỏ qua".</summary>
        [Fact]
        public async Task Save_marks_and_unmarks_ignored()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Lily Flower Earrings");

            Assert.True(Assert.Single(await SaveAsync(unitOfWork, new TranslationRequest { Source = "Lily Flower Earrings", Ignored = true })).Ignored);
            Assert.False(Assert.Single(await SaveAsync(unitOfWork, new TranslationRequest { Source = "Lily Flower Earrings", Ignored = false })).Ignored);
        }

        /// <summary>Gửi cùng chữ hai lần thì giữ lần sau cùng.</summary>
        [Fact]
        public async Task Save_same_source_twice_keeps_the_last_one()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();

            var saved = await SaveAsync(unitOfWork,
                new TranslationRequest { Source = "Báo cáo", De = "Erst" },
                new TranslationRequest { Source = "Báo cáo ", De = "Bericht" });

            Assert.Equal("Bericht", Assert.Single(saved).De);
        }

        /// <summary>Danh sách từ điển sắp theo chữ gốc.</summary>
        [Fact]
        public async Task Query_returns_rows_sorted_by_source()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Tổng cộng", "Gesamt");
            unitOfWork.Seed("Báo cáo");

            var result = await new GetTranslationsHandler(unitOfWork).Handle(new GetTranslationsQuery(), CancellationToken.None);

            Assert.Equal(["Báo cáo", "Tổng cộng"], result.Data!.Select(x => x.Source).ToArray());
        }

        /// <summary>Chữ gốc trống (hoặc toàn khoảng trắng) bị từ chối.</summary>
        [Theory]
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData("Khoản thu", true)]
        public void Validators_require_a_source(string source, bool valid)
        {
            Assert.Equal(valid, new SaveTranslationsValidator().Validate(
                new SaveTranslationsCommand { Items = [new TranslationRequest { Source = source, De = "x" }] }).IsValid);
            Assert.Equal(valid, new DiscoverTranslationsValidator().Validate(
                new DiscoverTranslationsCommand { Sources = [source] }).IsValid);
        }

        /// <summary>Từ chối chữ quá dài, bản dịch quá dài và lô quá 300 chữ.</summary>
        [Fact]
        public void Validators_reject_too_long_texts_and_too_big_batches()
        {
            var longSource = new string('a', Translation.SourceMaxLength + 1);
            var longText = new string('a', Translation.TextMaxLength + 1);

            Assert.False(new SaveTranslationsValidator().Validate(
                new SaveTranslationsCommand { Items = [new TranslationRequest { Source = longSource }] }).IsValid);
            Assert.False(new SaveTranslationsValidator().Validate(
                new SaveTranslationsCommand { Items = [new TranslationRequest { Source = "Khoản thu", De = longText }] }).IsValid);
            Assert.False(new DiscoverTranslationsValidator().Validate(
                new DiscoverTranslationsCommand { Sources = Enumerable.Range(0, Translation.DiscoverBatchMax + 1).Select(i => $"chữ {i}").ToList() }).IsValid);
        }

        /// <summary>Xóa chỉ các chữ được gửi lên.</summary>
        [Fact]
        public async Task Delete_removes_only_the_sources_sent()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Biên LN");
            unitOfWork.Seed("Tổng cộng", "Gesamt");

            var result = await new DeleteTranslationsHandler(unitOfWork)
                .Handle(new DeleteTranslationsCommand { Sources = [" Biên  LN ", "Không có"] }, CancellationToken.None);

            Assert.Equal(1, result.Data!.Deleted);
            Assert.Equal("Tổng cộng", Assert.Single(unitOfWork.Rows).Source);
        }

        /// <summary>Không có gì để xóa thì không lưu gì.</summary>
        [Fact]
        public async Task Delete_with_nothing_to_remove_does_not_commit()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();

            var result = await new DeleteTranslationsHandler(unitOfWork)
                .Handle(new DeleteTranslationsCommand { Sources = ["Không có"] }, CancellationToken.None);

            Assert.Equal(0, result.Data!.Deleted);
            Assert.Equal(0, unitOfWork.Commits);
        }

        /// <summary>Gọi handler gom chữ kèm trang đang hiện chữ.</summary>
        private static async Task DiscoverOnPageAsync(InMemoryTranslationUnitOfWork unitOfWork, string? page, params string[] sources)
        {
            var result = await new DiscoverTranslationsHandler(unitOfWork)
                .Handle(new DiscoverTranslationsCommand { Sources = [.. sources], Page = page }, CancellationToken.None);
            Assert.True(result.Succeeded);
        }

        /// <summary>Gom chữ kèm trang: chữ mới và chữ đã có đều được ghi thêm trang, không ghi trùng.</summary>
        [Fact]
        public async Task Discover_records_pages_for_new_and_known_sources()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Khoản thu", "Einnahmen");

            await DiscoverOnPageAsync(unitOfWork, "/reports", "Khoản thu", "Thành tiền");
            await DiscoverOnPageAsync(unitOfWork, " /incomes ", "Khoản thu");
            await DiscoverOnPageAsync(unitOfWork, "/reports", "Khoản thu");

            Assert.Equal("/reports,/incomes", unitOfWork.Rows.Single(x => x.Source == "Khoản thu").Pages);
            Assert.Equal("/reports", unitOfWork.Rows.Single(x => x.Source == "Thành tiền").Pages);
            Assert.Equal("Einnahmen", unitOfWork.Rows.Single(x => x.Source == "Khoản thu").De);
            Assert.Equal(2, unitOfWork.Commits);
        }

        /// <summary>Không gửi trang thì chữ đã có không đổi gì và không lưu.</summary>
        [Fact]
        public async Task Discover_without_page_keeps_known_rows_untouched()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Khoản thu");

            await DiscoverOnPageAsync(unitOfWork, null, "Khoản thu");

            Assert.Null(unitOfWork.Rows.Single().Pages);
            Assert.Equal(0, unitOfWork.Commits);
        }

        /// <summary>Danh sách trang trả về cho frontend dạng mảng.</summary>
        [Fact]
        public async Task Query_returns_pages_as_list()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Khoản thu");
            unitOfWork.Rows[0].Pages = "/reports,/incomes";

            var result = await new GetTranslationsHandler(unitOfWork).Handle(new GetTranslationsQuery(), CancellationToken.None);

            Assert.Equal(["/reports", "/incomes"], result.Data!.Single().Pages);
        }

        /// <summary>Trang phải là đường dẫn bắt đầu bằng "/", không có dấu phẩy, không quá dài; bỏ trống được.</summary>
        [Theory]
        [InlineData(null, true)]
        [InlineData("/reports", true)]
        [InlineData("reports", false)]
        [InlineData("/a,/b", false)]
        public void Discover_validator_checks_page(string? page, bool valid)
        {
            Assert.Equal(valid, new DiscoverTranslationsValidator().Validate(
                new DiscoverTranslationsCommand { Sources = ["Khoản thu"], Page = page }).IsValid);
            Assert.False(new DiscoverTranslationsValidator().Validate(
                new DiscoverTranslationsCommand { Sources = ["Khoản thu"], Page = "/" + new string('a', Translation.PageMaxLength) }).IsValid);
        }
        /// <summary>Lưu bản dịch ghi lịch sử cho chữ đổi bản dịch / cờ bỏ qua (trước → sau); không đổi gì thì không ghi.</summary>
        [Fact]
        public async Task Save_logs_history_only_for_real_changes()
        {
            var unitOfWork = new InMemoryTranslationUnitOfWork();
            unitOfWork.Seed("Tổng cộng", "Summe");
            unitOfWork.Seed("Khoản thu", "Einnahmen");
            unitOfWork.Seed("Mina Store");

            await SaveAsync(unitOfWork,
                new TranslationRequest { Source = "Tổng cộng", De = " Gesamt " },
                new TranslationRequest { Source = "Khoản thu", De = "Einnahmen" },
                new TranslationRequest { Source = "Mina Store", Ignored = true },
                new TranslationRequest { Source = "Chữ mới" });

            Assert.Equal(2, unitOfWork.AuditLogs.Count);
            var renamed = unitOfWork.AuditLogs.Single(x => x.Label == "Tổng cộng");
            Assert.Equal((AuditActions.EntityTranslation, AuditActions.Update, 0L), (renamed.EntityType, renamed.Action, renamed.EntityId));
            Assert.Contains("\"de\":{\"from\":\"Summe\",\"to\":\"Gesamt\"}", renamed.Changes);
            Assert.Contains("\"ignored\":{\"from\":\"false\",\"to\":\"true\"}", unitOfWork.AuditLogs.Single(x => x.Label == "Mina Store").Changes);
        }
    }
}
