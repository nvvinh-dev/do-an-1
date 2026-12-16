using SmartRent.Domain.Enums;

namespace SmartRent.Domain.Entities;

/// <summary>
/// Một lượt thanh toán của hóa đơn: người thuê báo tay kèm minh chứng, chờ Chủ trọ sở hữu xác nhận; hoặc hệ thống ghi
/// khi giao dịch qua cổng thanh toán giả lập thành công, ở DaXacNhan ngay (BR-29). Một hóa đơn có thể có nhiều lượt.
/// </summary>
public class PaymentReport
{
    public long Id { get; set; }

    public long InvoiceId { get; set; }

    public Invoice Invoice { get; set; } = null!;

    public PaymentReportSource Source { get; set; }

    /// <summary>Giao dịch sinh ra lượt này; có giá trị khi <see cref="Source"/> là CongThanhToan.</summary>
    public long? PaymentTransactionId { get; set; }

    public PaymentTransaction? PaymentTransaction { get; set; }

    /// <summary>Số tiền người thuê khai đã trả.</summary>
    public decimal ReportedAmount { get; set; }

    /// <summary>Minh chứng chuyển khoản: bắt buộc khi báo tay, không có khi trả qua cổng.</summary>
    public string? ProofImageUrl { get; set; }

    public DateTimeOffset ReportedAt { get; set; }

    public PaymentReportStatus Status { get; set; }

    public long? ConfirmedByUserId { get; set; }

    public DateTimeOffset? ConfirmedAt { get; set; }

    /// <summary>Số tiền Chủ trọ xác nhận thực thu.</summary>
    public decimal? ConfirmedAmount { get; set; }

    /// <summary>Bắt buộc có giá trị khi <see cref="Status"/> là TuChoiXacNhan.</summary>
    public string? RejectReason { get; set; }
}
