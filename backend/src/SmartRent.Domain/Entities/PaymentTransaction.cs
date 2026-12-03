using System.Security.Cryptography;
using SmartRent.Domain.Enums;

namespace SmartRent.Domain.Entities;

/// <summary>
/// Một lần người thuê trả một khoản qua cổng thanh toán giả lập (BR-29): tiền cọc của một hợp đồng hoặc toàn bộ phần
/// còn phải trả của một hóa đơn. Số tiền do server chốt lúc tạo, hạn 15 phút. Giao dịch không bao giờ bị xóa
/// (database-design mục 6.4).
/// </summary>
public class PaymentTransaction
{
    /// <summary>FR-151: giao dịch hết hạn sau 15 phút kể từ khi tạo.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    /// <summary>Ký tự của phần ngẫu nhiên trong mã giao dịch: chữ in hoa và chữ số.</summary>
    private const string CodeAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    private const int CodeRandomLength = 6;

    public long Id { get; set; }

    /// <summary>Mã giao dịch phía SmartRent, dùng trong URL và trong kết quả cổng gửi về, ví dụ SR261201A7K2Q9.</summary>
    public string Code { get; set; } = string.Empty;

    public PaymentTransactionPurpose Purpose { get; set; }

    /// <summary>Có giá trị khi <see cref="Purpose"/> là HoaDon.</summary>
    public long? InvoiceId { get; set; }

    public Invoice? Invoice { get; set; }

    /// <summary>Có giá trị khi <see cref="Purpose"/> là TienCoc.</summary>
    public long? ContractId { get; set; }

    public Contract? Contract { get; set; }

    /// <summary>Người thuê đứng tên tạo giao dịch, lấy từ token.</summary>
    public long PayerUserId { get; set; }

    /// <summary>Số đồng nguyên, lớn hơn 0: phần còn phải trả của hóa đơn hoặc tiền cọc của hợp đồng.</summary>
    public decimal Amount { get; set; }

    public PaymentTransactionStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary><see cref="CreatedAt"/> + 15 phút (FR-151).</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Thời điểm giao dịch rời ChoThanhToan.</summary>
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>Mã do cổng trả về trong kết quả.</summary>
    public string? GatewayTransactionNo { get; set; }

    /// <summary>Bắt buộc khi <see cref="Status"/> là ThatBai; tiếng Việt có dấu, người thuê đọc được.</summary>
    public string? FailureReason { get; set; }

    /// <summary>Chỉ giao dịch ChoThanhToan còn nhận kết quả; bốn trạng thái còn lại là trạng thái kết thúc.</summary>
    public bool IsPending => Status == PaymentTransactionStatus.ChoThanhToan;

    /// <summary>FR-151: đã quá <see cref="ExpiresAt"/>. Giao dịch ChoThanhToan đã quá hạn không được coi là đang chờ.</summary>
    public bool IsExpired(DateTimeOffset now) => now > ExpiresAt;

    /// <summary>
    /// Giao dịch mới ở ChoThanhToan, hạn 15 phút (FR-151). <paramref name="amount"/> do server tính: phần còn phải trả của
    /// hóa đơn hoặc tiền cọc của hợp đồng (BR-29).
    /// </summary>
    /// <exception cref="ArgumentException">Khoản không khớp mục đích, hoặc số tiền không lớn hơn 0 — lỗi lập trình.</exception>
    public static PaymentTransaction Create(
        PaymentTransactionPurpose purpose,
        long targetId,
        long payerUserId,
        decimal amount,
        DateTimeOffset now)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("Số tiền giao dịch phải lớn hơn 0.", nameof(amount));
        }

        return new PaymentTransaction
        {
            Code = GenerateCode(now),
            Purpose = purpose,
            InvoiceId = purpose == PaymentTransactionPurpose.HoaDon ? targetId : null,
            ContractId = purpose == PaymentTransactionPurpose.TienCoc ? targetId : null,
            PayerUserId = payerUserId,
            Amount = amount,
            Status = PaymentTransactionStatus.ChoThanhToan,
            CreatedAt = now,
            ExpiresAt = now + Lifetime
        };
    }

    /// <summary>
    /// Mã giao dịch (database-design mục 6.4): <c>SR</c> + ngày tạo <c>yyMMdd</c> theo giờ Việt Nam + 6 ký tự ngẫu nhiên
    /// chữ in hoa và chữ số, sinh bằng bộ sinh số ngẫu nhiên an toàn — không đoán được từ id hay từ mã khác.
    /// </summary>
    public static string GenerateCode(DateTimeOffset now)
        => $"SR{VietnamTime.DateOf(now):yyMMdd}{RandomNumberGenerator.GetString(CodeAlphabet, CodeRandomLength)}";

    /// <summary>
    /// FR-151: người thuê tạo giao dịch mới cho cùng khoản — giao dịch đang chờ sang Đã hủy, hoặc Hết hạn nếu đã quá hạn.
    /// </summary>
    /// <exception cref="InvalidOperationException">Gọi khi giao dịch không còn ChoThanhToan — lỗi lập trình.</exception>
    public void Supersede(DateTimeOffset now)
    {
        EnsurePending(nameof(Supersede));

        Finish(IsExpired(now) ? PaymentTransactionStatus.HetHan : PaymentTransactionStatus.DaHuy, now, null, null);
    }

    /// <summary>
    /// FR-151: giao dịch đang chờ đã quá hạn sang Hết hạn khi có request chạm tới nó; không có tác vụ định kỳ cho việc
    /// này. Trả <c>true</c> khi vừa đổi trạng thái.
    /// </summary>
    public bool ExpireIfDue(DateTimeOffset now, string? gatewayTransactionNo = null)
    {
        if (!IsPending || !IsExpired(now))
        {
            return false;
        }

        Finish(PaymentTransactionStatus.HetHan, now, gatewayTransactionNo, null);
        return true;
    }

    /// <summary>Kết quả hợp lệ, khoản đã được ghi nhận tiền trong cùng transaction.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi giao dịch không còn ChoThanhToan — lỗi lập trình.</exception>
    public void Succeed(string gatewayTransactionNo, DateTimeOffset now)
    {
        EnsurePending(nameof(Succeed));

        Finish(PaymentTransactionStatus.ThanhCong, now, gatewayTransactionNo, null);
    }

    /// <summary>
    /// FR-152: cổng báo thất bại, hoặc kết quả thành công mà SmartRent không ghi nhận được — lý do bắt buộc, người thuê
    /// đọc được.
    /// </summary>
    /// <exception cref="InvalidOperationException">Gọi khi giao dịch không còn ChoThanhToan — lỗi lập trình.</exception>
    public void Fail(string reason, string gatewayTransactionNo, DateTimeOffset now)
    {
        EnsurePending(nameof(Fail));

        Finish(PaymentTransactionStatus.ThatBai, now, gatewayTransactionNo, reason);
    }

    /// <summary>Người thuê hủy trên trang cổng: cổng gửi kết quả Huy.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi giao dịch không còn ChoThanhToan — lỗi lập trình.</exception>
    public void CancelByGateway(string gatewayTransactionNo, DateTimeOffset now)
    {
        EnsurePending(nameof(CancelByGateway));

        Finish(PaymentTransactionStatus.DaHuy, now, gatewayTransactionNo, null);
    }

    private void Finish(
        PaymentTransactionStatus status,
        DateTimeOffset now,
        string? gatewayTransactionNo,
        string? failureReason)
    {
        Status = status;
        CompletedAt = now;
        GatewayTransactionNo = gatewayTransactionNo;
        FailureReason = failureReason;
    }

    private void EnsurePending(string operation)
    {
        if (!IsPending)
        {
            throw new InvalidOperationException(
                $"Giao dịch {Code} ở trạng thái {Status}: không thực hiện được {operation}.");
        }
    }
}
