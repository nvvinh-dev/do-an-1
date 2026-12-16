using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace SmartRent.Domain;

/// <summary>
/// Kết quả cổng thanh toán gửi về <c>POST /payments/ipn</c> (api-design mục 9.2). Giữ nguyên chuỗi <see cref="Result"/> và
/// <see cref="PaidAt"/> như trong body, vì chữ ký tính trên đúng các chuỗi đó.
/// </summary>
public sealed record PaymentGatewayMessage(
    string Code,
    string GatewayTransactionNo,
    decimal Amount,
    string Result,
    string PaidAt,
    string Signature)
{
    /// <summary>
    /// Chuỗi được ký: <c>code|gatewayTransactionNo|amount|result|paidAt</c>. <c>amount</c> là số không có phần lẻ thừa —
    /// <c>2350000</c>, không phải <c>2350000.00</c>; số có phần lẻ giữ phần lẻ để không ký nhầm một số đã làm tròn.
    /// </summary>
    public string SignedContent
        => string.Join(
            '|',
            Code,
            GatewayTransactionNo,
            Amount.ToString("0.############################", CultureInfo.InvariantCulture),
            Result,
            PaidAt);

    /// <summary>
    /// HMAC-SHA256 của <see cref="SignedContent"/> (UTF-8) với khóa <paramref name="secret"/>, dạng hex chữ thường.
    /// Cổng giả lập ký và <c>POST /payments/ipn</c> kiểm chữ ký bằng cùng hàm này, để hai bên không lệch cách ghép chuỗi.
    /// </summary>
    public string ComputeSignature(string secret)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(SignedContent));
        return Convert.ToHexStringLower(hash);
    }

    /// <summary>
    /// FR-152, security-design mục 9 điều 19: so chữ ký bằng <see cref="CryptographicOperations.FixedTimeEquals"/> để
    /// thời gian phản hồi không lộ chữ ký đúng tới ký tự nào.
    /// </summary>
    public bool HasValidSignature(string secret)
        => CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(ComputeSignature(secret)),
            Encoding.UTF8.GetBytes(Signature));

    /// <summary>Cùng kết quả, kèm chữ ký tính bằng <paramref name="secret"/> — dùng ở phía cổng.</summary>
    public PaymentGatewayMessage SignedWith(string secret) => this with { Signature = ComputeSignature(secret) };
}
