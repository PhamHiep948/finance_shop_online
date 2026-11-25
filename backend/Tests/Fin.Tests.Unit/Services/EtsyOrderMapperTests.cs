// Test đổi đơn Etsy thành dữ liệu khoản thu.
using Fin.Infrastructure.Finance.Models;
using Fin.Service.Finance.Services;

namespace Fin.Tests.Unit.Services
{
    /// <summary>Kiểm tra cách tính tiền, thuế và tên của đơn Etsy.</summary>
    public sealed class EtsyOrderMapperTests
    {
        /// <summary>Tạo một đơn Etsy thử với loại tiền, nước, thành tiền, ship, thuế và số dòng sản phẩm.</summary>
        private static EtsyReceipt Receipt(string currency, string country, decimal subtotal, decimal shipping, decimal tax = 0, int items = 1) =>
            new("4136894034", new DateOnly(2026, 8, 6), currency,
                Enumerable.Range(1, items).Select(i => new EtsyReceiptItem($"Lilie Blumen {i}", 1)).ToList(),
                subtotal, 0, subtotal, shipping, tax, country, 0);

        /// <summary>Đơn trong EU: tiền nhận về là số sau thuế, số trước thuế tính ngược theo 19%.</summary>
        [Fact]
        public void Eu_order_treats_received_money_as_post_tax_amount()
        {
            var order = EtsyOrderMapper.Map(Receipt("USD", "DE", 3.29m, 7m), 19m);

            Assert.Equal("IN_EU", order.SaleRegion);
            Assert.Equal(10.29m, order.AmountAfterTax);
            Assert.Equal(8.65m, order.Amount);
            Assert.Equal(1.64m, order.Tax);
            Assert.Equal(19m, order.TaxPercent);
        }

        /// <summary>Đơn ngoài EU: tiền nhận về là trước thuế, cộng thêm thuế Etsy thu.</summary>
        [Fact]
        public void Non_eu_order_adds_collected_sales_tax_on_top()
        {
            var order = EtsyOrderMapper.Map(Receipt("USD", "US", 20m, 5m, tax: 2m), 19m);

            Assert.Equal("OUTSIDE_EU", order.SaleRegion);
            Assert.Equal(25m, order.Amount);
            Assert.Equal(8m, order.TaxPercent);
            Assert.Equal(27m, order.AmountAfterTax);
        }

        /// <summary>Đơn bằng EUR giữ nguyên số EUR, không quy đổi, không có ghi chú tỷ giá.</summary>
        [Fact]
        public void Eur_order_keeps_the_euro_amounts_without_converting()
        {
            var order = EtsyOrderMapper.Map(Receipt("EUR", "US", 10m, 2.5m, tax: 1m), 19m);

            Assert.Equal("EUR", order.Currency);
            Assert.Equal(12.5m, order.Amount);
            Assert.Equal(13.5m, order.AmountAfterTax);
            Assert.Null(order.Note);
        }

        /// <summary>Đơn bằng loại tiền khác USD / EUR được ghi chú là chưa quy đổi.</summary>
        [Fact]
        public void Order_in_another_currency_is_noted_as_not_converted()
        {
            var order = EtsyOrderMapper.Map(Receipt("GBP", "US", 10m, 0m), 19m);

            Assert.Equal(10m, order.Amount);
            Assert.Contains("Đơn bằng GBP, chưa quy đổi.", order.Note);
        }

        /// <summary>
        /// Số sau thuế = trước thuế + thuế Etsy thu, không tính lại từ % đã làm tròn (123,45 × 1,0821 = 133,59 sẽ lệch
        /// 1 cent so với tiền thực nhận 133,58).
        /// </summary>
        [Fact]
        public void Non_eu_after_tax_is_amount_plus_collected_tax_not_recomputed_from_rounded_percent()
        {
            var order = EtsyOrderMapper.Map(Receipt("USD", "US", 123.45m, 0m, tax: 10.13m), 19m);

            Assert.Equal(8.21m, order.TaxPercent);
            Assert.Equal(133.58m, order.AmountAfterTax);
            Assert.Equal(10.13m, order.Tax);
        }

        /// <summary>Đơn nhiều sản phẩm: tên là sản phẩm đầu kèm "+n sản phẩm", số lượng là tổng.</summary>
        [Fact]
        public void Several_items_are_summarised_in_the_title()
        {
            var order = EtsyOrderMapper.Map(Receipt("USD", "US", 10m, 0m, items: 3), 19m);

            Assert.Equal("Lilie Blumen 1 (+2 sản phẩm)", order.Description);
            Assert.Equal(3, order.Quantity);
        }
    }
}
