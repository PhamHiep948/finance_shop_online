// Đồng hồ cố định cho test.
namespace Fin.Tests.Unit.Support
{
    /// <summary>Đồng hồ luôn trả cùng một thời điểm; múi giờ máy coi như UTC.</summary>
    public sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        /// <summary>Cố định giờ máy là `localNow`.</summary>
        public FixedTimeProvider(DateTime localNow)
        {
            _now = new DateTimeOffset(localNow, TimeSpan.Zero);
        }

        /// <summary>Múi giờ máy: UTC (giờ máy = giờ UTC).</summary>
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        /// <summary>Thời điểm đã cố định.</summary>
        public override DateTimeOffset GetUtcNow() => _now;
    }
}
