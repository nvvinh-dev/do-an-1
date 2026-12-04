namespace SmartRent.Domain.Enums;

/// <summary>
/// Vòng đời giao dịch qua cổng thanh toán giả lập (tài liệu phân tích mục 8.10). Chỉ ChoThanhToan chuyển tiếp được;
/// bốn trạng thái còn lại là trạng thái kết thúc.
/// </summary>
public enum PaymentTransactionStatus
{
    ChoThanhToan,
    ThanhCong,
    ThatBai,
    DaHuy,
    HetHan
}
