// Danh sách mã lỗi trả về cho frontend, kèm câu báo lỗi tiếng Việt (thuộc tính Description).
using System.ComponentModel;

namespace Fin.Infrastructure.Shared.ErrorCodes
{
    /// <summary>
    /// Mã lỗi nghiệp vụ. Tiền tố cho biết nhóm: COM chung, CAT danh mục, GRP nhóm báo cáo, STS trạng thái đơn, SHP shop, LED khoản thu / chi,
    /// ATT chứng từ, TRS thùng rác, FX tỷ giá, ETS Etsy. Description là câu hiện cho người dùng.
    /// </summary>
    public enum ErrorCodeEnum
    {
        #region Common
        [Description("Có lỗi xảy ra, vui lòng thử lại.")]
        COM_ERR_000,
        [Description("Kỳ này đã khóa sổ.")]
        COM_ERR_001,
        #endregion

        #region Category
        [Description("Không tìm thấy loại.")]
        CAT_ERR_001,
        [Description("Loại này đã tồn tại.")]
        CAT_ERR_002,
        [Description("Loại này đang được sử dụng.")]
        CAT_ERR_003,
        [Description("Thùng rác còn khoản thuộc loại này.")]
        CAT_ERR_004,
        [Description("Danh mục không thuộc loại thu/chi đã chọn.")]
        CAT_ERR_005,
        #endregion

        #region Category group
        [Description("Không tìm thấy nhóm.")]
        GRP_ERR_001,
        [Description("Nhóm này đã tồn tại.")]
        GRP_ERR_002,
        #endregion

        #region Order status
        [Description("Không tìm thấy trạng thái đơn.")]
        STS_ERR_001,
        [Description("Trạng thái này đã tồn tại.")]
        STS_ERR_002,
        [Description("Không xóa được trạng thái mặc định.")]
        STS_ERR_003,
        #endregion

        #region Shop
        [Description("Không tìm thấy shop.")]
        SHP_ERR_001,
        [Description("Shop này đã tồn tại.")]
        SHP_ERR_002,
        [Description("Shop đang có khoản thu / chi, không xóa được.")]
        SHP_ERR_003,
        #endregion

        #region Ledger entry
        [Description("Không tìm thấy khoản thu / chi.")]
        LED_ERR_001,
        [Description("Khoản nhập từ Etsy không được sửa, chỉ có thể xóa.")]
        LED_ERR_002,
        [Description("Kiểm tra lại số tiền và % thuế.")]
        LED_ERR_003,
        [Description("Khoản chi đã kiểm tra nên đang khóa. Bấm \"Bỏ kiểm tra\" để sửa.")]
        LED_ERR_004,
        [Description("Khoản chi còn thiếu thông tin, chưa đánh dấu kiểm tra được.")]
        LED_ERR_005,
        #endregion

        #region Attachment
        [Description("Không tìm thấy chứng từ.")]
        ATT_ERR_001,
        [Description("Chưa chọn file nào.")]
        ATT_ERR_002,
        [Description("Hãy gửi file dạng multipart/form-data.")]
        ATT_ERR_003,
        [Description("File không hợp lệ.")]
        ATT_ERR_004,
        #endregion

        #region Trash
        [Description("Không tìm thấy khoản trong thùng rác.")]
        TRS_ERR_001,
        #endregion

        #region Exchange rate
        [Description("Tháng phải có dạng yyyy-MM.")]
        FX_ERR_001,
        [Description("Mỗi lần xem tối đa 36 tháng.")]
        FX_ERR_002,
        [Description("Không tìm thấy tỷ giá của tháng này.")]
        FX_ERR_003,
        [Description("Ngày phải có dạng yyyy-MM-dd.")]
        FX_ERR_004,
        [Description("Không tìm thấy tỷ giá của ngày này.")]
        FX_ERR_005,
        #endregion

        #region Etsy
        [Description("Chưa kết nối Etsy: điền key và bấm \"Kết nối Etsy\" trước.")]
        ETS_ERR_001,
        [Description("Chưa chọn đơn nào để nhập.")]
        ETS_ERR_002,
        #endregion
    }
}
