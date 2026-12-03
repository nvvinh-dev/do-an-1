namespace SmartRent.Domain.Enums;

/// <summary>
/// Hình thức giao tiền — khi nhận cọc và khi hoàn cọc. CongThanhToan chỉ do hệ thống ghi vào hình thức nhận cọc khi
/// người thuê trả cọc qua cổng thanh toán giả lập (BR-29); Chủ trọ ghi tay chỉ chọn TienMat hoặc ChuyenKhoan
/// (<see cref="PaymentMethods.Manual"/>).
/// </summary>
public enum PaymentMethod
{
    TienMat,
    ChuyenKhoan,
    CongThanhToan
}

public static class PaymentMethods
{
    /// <summary>Hình thức Chủ trọ được chọn khi xác nhận nhận cọc, hoàn cọc hay hoàn tất thanh lý (api-design mục 8).</summary>
    public static readonly PaymentMethod[] Manual = [PaymentMethod.TienMat, PaymentMethod.ChuyenKhoan];
}
