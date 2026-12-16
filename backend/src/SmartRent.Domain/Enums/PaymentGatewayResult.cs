namespace SmartRent.Domain.Enums;

/// <summary>Kết quả cổng thanh toán gửi về cho một giao dịch (api-design mục 9.2).</summary>
public enum PaymentGatewayResult
{
    ThanhCong,
    ThatBai,
    Huy
}
