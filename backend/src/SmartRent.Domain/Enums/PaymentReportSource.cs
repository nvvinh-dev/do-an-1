namespace SmartRent.Domain.Enums;

/// <summary>
/// Nguồn của một lượt thanh toán hóa đơn: người thuê báo tay kèm minh chứng, hoặc hệ thống ghi khi giao dịch qua cổng
/// thanh toán giả lập thành công (BR-29).
/// </summary>
public enum PaymentReportSource
{
    BaoTay,
    CongThanhToan
}
