// Cấu hình khóa sổ (mục "PeriodLock").
namespace Fin.Infrastructure.Finance.Options
{
    /// <summary>Khóa sổ theo quý / tháng / năm, kèm số ngày gia hạn sau khi hết kỳ.</summary>
    public sealed class PeriodLockOptions
    {
        public const string SectionName = "PeriodLock";

        /// <summary>Mặc định tắt: khoản của mọi tháng, quý, năm đã qua đều sửa được.</summary>
        public bool Enabled { get; set; }
        public string Period { get; set; } = "Quarter";
        public int GraceDays { get; set; } = 1;
    }
}
