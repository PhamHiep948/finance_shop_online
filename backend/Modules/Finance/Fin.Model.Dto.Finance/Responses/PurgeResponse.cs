// Kết quả xóa hẳn khỏi thùng rác.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Số khoản đã xóa hẳn.</summary>
    public sealed class PurgeResponse
    {
        /// <summary>Tạo kết quả với số khoản đã xóa hẳn.</summary>
        public PurgeResponse(int purged) => Purged = purged;

        public int Purged { get; }
    }
}
