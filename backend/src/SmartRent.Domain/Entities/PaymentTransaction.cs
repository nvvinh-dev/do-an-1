using SmartRent.Domain.Enums;

namespace SmartRent.Domain.Entities;

/// <summary>
/// Một lần người thuê trả một khoản qua cổng thanh toán giả lập (BR-29): tiền cọc của một hợp đồng hoặc toàn bộ phần
/// còn phải trả của một hóa đơn. Số tiền do server chốt lúc tạo, hạn 15 phút. Giao dịch không bao giờ bị xóa
/// (database-design mục 6.4).
/// </summary>
public class PaymentTransaction
{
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
}
