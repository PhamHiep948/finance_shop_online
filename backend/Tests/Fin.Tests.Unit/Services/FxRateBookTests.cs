// Test sổ tỷ giá: chọn tỷ giá cho từng ngày.
using Fin.Infrastructure.Finance.Models;
using Fin.Service.Finance.Services;

namespace Fin.Tests.Unit.Services
{
    /// <summary>Kiểm tra thứ tự ưu tiên tỷ giá: ngày → tháng → mặc định 1.</summary>
    public sealed class FxRateBookTests
    {
        private static readonly FxRateBook Book = new(
            new Dictionary<string, decimal> { ["2026-08"] = 1.16m },
            new Dictionary<DateOnly, decimal> { [new DateOnly(2026, 8, 6)] = 1.2m });

        /// <summary>Ngày có tỷ giá riêng thì dùng tỷ giá đó thay vì tỷ giá tháng.</summary>
        [Fact]
        public void A_typed_day_wins_over_the_month()
        {
            Assert.Equal((1.2m, FxRateSource.Daily), Book.EurToUsd(new DateOnly(2026, 8, 6)));
        }

        /// <summary>Các ngày khác trong tháng dùng tỷ giá tháng.</summary>
        [Fact]
        public void Other_days_of_the_month_use_the_monthly_rate()
        {
            Assert.Equal((1.16m, FxRateSource.Monthly), Book.EurToUsd(new DateOnly(2026, 8, 7)));
        }

        /// <summary>Tháng không có tỷ giá nào thì 1 EUR = 1 USD.</summary>
        [Fact]
        public void A_month_without_any_rate_converts_one_to_one()
        {
            Assert.Equal((1m, FxRateSource.Default), Book.EurToUsd(new DateOnly(2026, 9, 1)));
        }

        /// <summary>Số tiền USD không bao giờ bị quy đổi.</summary>
        [Fact]
        public void Usd_amounts_are_never_converted()
        {
            Assert.Equal(1m, Book.ToUsdRate("USD", new DateOnly(2026, 8, 6)));
        }

        /// <summary>Phí quảng cáo quy từng khoản theo tỷ giá ngày của nó.</summary>
        [Fact]
        public void Ads_convert_each_charge_at_the_rate_of_its_day()
        {
            var entries = new[]
            {
                new EtsyLedgerEntry(1, new DateOnly(2026, 8, 6), "PROLIST", "", -10m, "EUR"),
                new EtsyLedgerEntry(2, new DateOnly(2026, 8, 7), "PROLIST", "", -10m, "EUR"),
            };

            var month = EtsyAdsCalculator.Months(entries, new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31), new DateOnly(2026, 10, 24), Book, []).Single();

            Assert.Equal(20m, month.Ads);
            Assert.Equal(23.6m, month.AdsUsd);
        }
    }
}
