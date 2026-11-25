// Giá trị trước / sau của một trường trong lịch sử chỉnh sửa.
namespace Fin.Service.Finance.Services
{
    /// <summary>Một thay đổi: giá trị cũ (From) và giá trị mới (To), dạng chữ.</summary>
    public sealed record AuditChange(string? From, string? To);
}
