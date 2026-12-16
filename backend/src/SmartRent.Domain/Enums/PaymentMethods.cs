namespace SmartRent.Domain.Enums;

/// <summary>Các nhóm giá trị của <see cref="PaymentMethod"/> dùng khi kiểm tra đầu vào.</summary>
public static class PaymentMethods
{
    /// <summary>Hình thức Chủ trọ được chọn khi xác nhận nhận cọc, hoàn cọc hay hoàn tất thanh lý (api-design mục 8).</summary>
    public static readonly PaymentMethod[] Manual = [PaymentMethod.TienMat, PaymentMethod.ChuyenKhoan];
}
