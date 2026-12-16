using FluentValidation;
using SmartRent.Api.Contracts;
using SmartRent.Domain.Enums;

namespace SmartRent.Api.Validators;

/// <summary>api-design mục 9.2: có cả hai trường hoặc không có trường nào trả 400.</summary>
public class CreatePaymentRequestValidator : AbstractValidator<CreatePaymentRequest>
{
    public CreatePaymentRequestValidator()
    {
        RuleFor(x => x)
            .Must(x => x.InvoiceId.HasValue != x.ContractId.HasValue)
            .WithName("request")
            .WithMessage("Gửi đúng một trong hai trường invoiceId (trả hóa đơn) hoặc contractId (trả tiền cọc).");
    }
}

/// <summary>api-design mục 9.2: <c>result</c> nhận ThanhCong, ThatBai hoặc Huy; giá trị khác trả 400.</summary>
public class CompleteMockGatewayRequestValidator : AbstractValidator<CompleteMockGatewayRequest>
{
    public CompleteMockGatewayRequestValidator()
    {
        RuleFor(x => x.Result).NotNull().IsInEnum();
    }
}

/// <summary>
/// Bước 1 của xử lý kết quả (api-design mục 9.2): body sai cấu trúc trả 400, trước khi kiểm chữ ký. Giới hạn độ dài để
/// một request ẩn danh không đẩy chuỗi lớn vào bước tính HMAC và vào log.
/// </summary>
public class PaymentIpnRequestValidator : AbstractValidator<PaymentIpnRequest>
{
    private static readonly string[] Results = Enum.GetNames<PaymentGatewayResult>();

    public PaymentIpnRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.GatewayTransactionNo).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Amount).NotNull();
        RuleFor(x => x.Result)
            .NotEmpty()
            .Must(r => Results.Contains(r))
            .WithMessage("result chỉ nhận ThanhCong, ThatBai hoặc Huy.");
        RuleFor(x => x.PaidAt)
            .NotEmpty()
            .MaximumLength(40)
            .Must(p => DateTimeOffset.TryParse(p, System.Globalization.CultureInfo.InvariantCulture, out _))
            .WithMessage("paidAt phải là thời điểm dạng ISO 8601.");
        RuleFor(x => x.Signature).NotEmpty().MaximumLength(128);
    }
}
