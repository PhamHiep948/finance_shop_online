// Các loại danh mục: loại thu (nhóm sản phẩm), loại chi, phạm vi khoản chi.
namespace Fin.Domain.Finance.Constants
{
    /// <summary>Loại danh mục lưu trong bảng categories: INCOME, EXPENSE, SCOPE.</summary>
    public static class CategoryKinds
    {
        public const string Income = "INCOME";
        public const string Expense = "EXPENSE";
        public const string Scope = "SCOPE";

        /// <summary>Đổi tên loại trên địa chỉ API ("income", "expense", "scope") thành mã loại; sai thì null.</summary>
        public static string? FromRoute(string? type) => type?.Trim().ToLowerInvariant() switch
        {
            "income" => Income,
            "expense" => Expense,
            "scope" => Scope,
            _ => null,
        };

        /// <summary>Tên tiếng Việt của loại danh mục, dùng trong câu báo lỗi / lịch sử.</summary>
        public static string Label(string kind) => kind switch
        {
            Income => "Loại thu",
            Scope => "Phạm vi khoản chi",
            _ => "Loại chi",
        };
    }
}
