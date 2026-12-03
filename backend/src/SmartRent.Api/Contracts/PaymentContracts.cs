using SmartRent.Domain.Enums;

namespace SmartRent.Api.Contracts;

/// <summary>
/// <c>POST /payments</c> (api-design mục 9.2): đúng một trong hai trường — hóa đơn, hoặc tiền cọc của hợp đồng. Không có số
/// tiền: server tự tính (BR-29).
/// </summary>
public record CreatePaymentRequest(long? InvoiceId, long? ContractId);

/// <summary>Giao dịch qua cổng — response của <c>POST /payments</c> và <c>GET /payments/{code}</c>.</summary>
public record PaymentTransactionResponse(
    string Code,
    PaymentTransactionPurpose Purpose,
    long? InvoiceId,
    long? ContractId,
    decimal Amount,
    PaymentTransactionStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? CompletedAt,
    string? FailureReason,
    string PaymentUrl);

/// <summary><c>GET /mock-gateway/sessions/{code}</c>: thông tin trang cổng giả lập hiển thị.</summary>
public record MockGatewaySessionResponse(
    string Code,
    string MerchantName,
    string Description,
    decimal Amount,
    PaymentTransactionStatus Status,
    DateTimeOffset ExpiresAt);

/// <summary><c>POST /mock-gateway/sessions/{code}/complete</c>: kết quả người thuê chọn trên trang cổng.</summary>
public record CompleteMockGatewayRequest(PaymentGatewayResult? Result);

/// <summary>Trạng thái giao dịch sau khi xử lý kết quả — response của <c>complete</c> và <c>POST /payments/ipn</c>.</summary>
public record PaymentResultResponse(string Code, PaymentTransactionStatus Status);

/// <summary>
/// <c>POST /payments/ipn</c>: kết quả cổng gửi về. <see cref="Result"/> và <see cref="PaidAt"/> giữ dạng chuỗi vì chữ ký
/// tính trên đúng chuỗi trong body.
/// </summary>
public record PaymentIpnRequest(
    string? Code,
    string? GatewayTransactionNo,
    decimal? Amount,
    string? Result,
    string? PaidAt,
    string? Signature);
