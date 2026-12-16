using System.Globalization;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using SmartRent.Domain;
using SmartRent.Domain.Enums;

namespace SmartRent.Infrastructure.Payments;

/// <summary>
/// Cổng thanh toán giả lập (BR-29, architecture mục 5): đóng vai một cổng bên thứ ba, giữ khóa
/// <c>PaymentGateway:HashSecret</c>, dựng và ký kết quả khi người thuê chọn trên trang cổng. Kết quả đã ký đi vào đúng hàm
/// xử lý của <c>POST /payments/ipn</c> — gọi trong cùng tiến trình, không qua HTTP, nhưng vẫn qua bước kiểm chữ ký. Thay
/// bằng cổng thật về sau thì thay lớp này, phần nghiệp vụ không đổi.
/// </summary>
public class MockGateway
{
    private readonly PaymentGatewayOptions _options;

    public MockGateway(IOptions<PaymentGatewayOptions> options)
    {
        _options = options.Value;
    }

    /// <summary>
    /// api-design mục 9.2: <c>gatewayTransactionNo</c> dạng <c>MG-</c> + 8 chữ số ngẫu nhiên, <c>amount</c> bằng số tiền
    /// của giao dịch, <c>paidAt</c> là thời điểm hiện tại (UTC, ISO 8601), ký bằng khóa bí mật của cổng.
    /// </summary>
    public PaymentGatewayMessage BuildSignedResult(
        string code,
        decimal amount,
        PaymentGatewayResult result,
        DateTimeOffset now)
    {
        var gatewayTransactionNo = $"MG-{RandomNumberGenerator.GetInt32(0, 100_000_000):D8}";
        var paidAt = now.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

        return new PaymentGatewayMessage(code, gatewayTransactionNo, amount, result.ToString(), paidAt, string.Empty)
            .SignedWith(_options.HashSecret);
    }
}
