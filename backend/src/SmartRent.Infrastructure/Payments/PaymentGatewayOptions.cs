namespace SmartRent.Infrastructure.Payments;

/// <summary>Chế độ của cổng thanh toán (api-design mục 9.2, "Cấu hình").</summary>
public enum PaymentGatewayMode
{
    /// <summary>Tắt: endpoint cổng giả lập và nhận kết quả trả 404, tạo giao dịch trả 409.</summary>
    Off,

    /// <summary>Bật cổng thanh toán giả lập trong cùng tiến trình.</summary>
    Mock
}

/// <summary>
/// Cấu hình <c>PaymentGateway:*</c>. Khóa ký kết quả không nằm trong file cấu hình được commit — khi phát triển đặt bằng
/// User Secrets (security-design mục 5.3).
/// </summary>
public class PaymentGatewayOptions
{
    public const string SectionName = "PaymentGateway";

    /// <summary>api-design mục 9.2: khóa tối thiểu 32 ký tự.</summary>
    public const int MinHashSecretLength = 32;

    public PaymentGatewayMode Mode { get; set; } = PaymentGatewayMode.Off;

    /// <summary>Khóa HMAC-SHA256 ký và kiểm kết quả cổng gửi về.</summary>
    public string HashSecret { get; set; } = string.Empty;

    public bool IsEnabled => Mode != PaymentGatewayMode.Off;
}
