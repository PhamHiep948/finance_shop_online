// Kết quả chỉ chứa id của bản ghi vừa tạo.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Id của bản ghi vừa tạo.</summary>
    public sealed class IdResponse
    {
        /// <summary>Tạo kết quả với id.</summary>
        public IdResponse(long id) => Id = id;

        public long Id { get; }
    }
}
