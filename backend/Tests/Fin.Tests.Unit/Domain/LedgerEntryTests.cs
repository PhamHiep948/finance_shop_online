// Test entity LedgerEntry: tính số sau thuế và xóa mềm.
using Fin.Domain.Finance.Entities;

namespace Fin.Tests.Unit.Domain
{
    /// <summary>Kiểm tra cách khoản thu / chi tính tiền và vào / ra thùng rác.</summary>
    public sealed class LedgerEntryTests
    {
        /// <summary>Khoản nhập tay: số sau thuế tự tính từ số trước thuế và % thuế.</summary>
        [Fact]
        public void Manual_amounts_derive_the_post_tax_value()
        {
            var entry = new LedgerEntry();

            entry.SetAmounts(20m, 10m);

            Assert.Equal(22m, entry.AmountAfterTax);
        }

        /// <summary>Có sẵn số thực trả / thực nhận thì giữ đúng số đó, không tính lại.</summary>
        [Fact]
        public void A_known_paid_amount_is_kept_exactly()
        {
            var entry = new LedgerEntry();

            entry.SetAmounts(LedgerEntry.BeforeTax(5.79m, 19m), 19m, 5.79m);

            Assert.Equal(4.87m, entry.Amount);
            Assert.Equal(5.79m, entry.AmountAfterTax);
        }

        /// <summary>Xóa mềm đưa khoản vào thùng rác, khôi phục thì ra khỏi thùng rác.</summary>
        [Fact]
        public void Soft_delete_and_restore_toggle_the_trash_state()
        {
            var entry = new LedgerEntry();

            entry.SoftDelete(new DateTime(2026, 10, 5));
            Assert.True(entry.IsDeleted);

            entry.Restore();
            Assert.False(entry.IsDeleted);
        }
    }
}
