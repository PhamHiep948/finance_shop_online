// Test đọc / ghi JSON chi tiết khoản (cột details).
using Fin.Infrastructure.Finance.Contexts.Converters;

namespace Fin.Tests.Unit.Infrastructure
{
    /// <summary>Kiểm tra bộ đổi JSON chi tiết khoản đọc được dữ liệu cũ.</summary>
    public sealed class LedgerDetailsConverterTests
    {
        /// <summary>Đọc được JSON cũ: số viết dạng chữ, có khóa lạ thì bỏ qua.</summary>
        [Fact]
        public void Reads_legacy_json_with_numbers_as_text_and_unknown_keys()
        {
            var details = LedgerDetailsConverter.Deserialize("""{"unitPrice":"5.49","itemTotal":10,"linkedIncomeId":"7","note":"x"}""");

            Assert.Equal(5.49m, details.UnitPrice);
            Assert.Equal(10m, details.ItemTotal);
            Assert.Equal("x", details.Note);
        }

        /// <summary>JSON hỏng hoặc trống thành chi tiết rỗng, không báo lỗi.</summary>
        [Fact]
        public void Broken_or_empty_json_becomes_empty_details()
        {
            Assert.Null(LedgerDetailsConverter.Deserialize("{not json").Note);
            Assert.Null(LedgerDetailsConverter.Deserialize(null).Note);
            Assert.Null(LedgerDetailsConverter.Deserialize("""{"unitPrice":""}""").UnitPrice);
        }
    }
}
