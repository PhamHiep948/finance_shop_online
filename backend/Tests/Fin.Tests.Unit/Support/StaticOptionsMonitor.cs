// Cấu hình cố định cho test (thay cho IOptionsMonitor thật).
using Microsoft.Extensions.Options;

namespace Fin.Tests.Unit.Support
{
    /// <summary>Trả mãi một giá trị cấu hình; không báo thay đổi.</summary>
    public sealed class StaticOptionsMonitor<T> : IOptionsMonitor<T>
    {
        /// <summary>Cố định giá trị cấu hình.</summary>
        public StaticOptionsMonitor(T value) => CurrentValue = value;

        public T CurrentValue { get; }

        /// <summary>Trả giá trị cố định (bỏ qua tên).</summary>
        public T Get(string? name) => CurrentValue;

        /// <summary>Không bao giờ thay đổi nên không đăng ký gì.</summary>
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
