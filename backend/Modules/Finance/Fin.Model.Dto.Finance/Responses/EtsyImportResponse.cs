// Kết quả nhập đơn Etsy thành khoản thu.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Số đơn đã nhập và số đơn bỏ qua (trùng hoặc không hợp lệ).</summary>
    public sealed class EtsyImportResponse
    {
        /// <summary>Tạo kết quả với số đơn nhập và số đơn bỏ qua.</summary>
        public EtsyImportResponse(int imported, int skipped)
        {
            Imported = imported;
            Skipped = skipped;
        }

        public int Imported { get; }
        public int Skipped { get; }
    }
}
