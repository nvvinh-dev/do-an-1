using FluentValidation;
using SmartRent.Api.Contracts;
using SmartRent.Domain.Enums;

namespace SmartRent.Api.Validators;

/// <summary>
/// Ràng buộc giá trị của điều khoản hợp đồng — sai trả 400 (api-design.md mục 8).
/// Ngày bắt đầu, ngày kết thúc và tổng số người ở là quy tắc nghiệp vụ, trả 422 ở ContractService.
/// </summary>
public class ContractTermsRequestValidator : AbstractValidator<ContractTermsRequest>
{
    public ContractTermsRequestValidator()
    {
        // Tiền là số đồng nguyên, tối đa 12 chữ số như phần nguyên của cột tiền numeric(14,2) (api-design mục 1). Chỉ số
        // vượt numeric(12,2) thì PostgreSQL báo tràn số, nên chặn ở đây (400).
        RuleFor(x => x.RentPrice).NotNull().GreaterThan(0).PrecisionScale(12, 0, true);
        RuleFor(x => x.ElectricityUnitPrice).NotNull().GreaterThanOrEqualTo(0).PrecisionScale(12, 0, true);
        RuleFor(x => x.WaterUnitPrice).NotNull().GreaterThanOrEqualTo(0).PrecisionScale(12, 0, true);
        RuleFor(x => x.DepositAmount).NotNull().GreaterThanOrEqualTo(0).PrecisionScale(12, 0, true);
        RuleFor(x => x.InitialElectricityIndex).NotNull().GreaterThanOrEqualTo(0).PrecisionScale(12, 2, true);
        RuleFor(x => x.InitialWaterIndex).NotNull().GreaterThanOrEqualTo(0).PrecisionScale(12, 2, true);
        RuleFor(x => x.StartDate).NotNull();
        RuleFor(x => x.EndDate).NotNull();
        RuleFor(x => x.PaymentDueDays).NotNull().InclusiveBetween(1, 30);

        // ChildRules bỏ qua phần tử null, nên phải chặn null riêng.
        RuleForEach(x => x.ServiceFees).NotNull().ChildRules(fee =>
        {
            fee.RuleFor(f => f.Name).NotEmpty();
            fee.RuleFor(f => f.Amount).NotNull().GreaterThanOrEqualTo(0).PrecisionScale(12, 0, true);
        });

        // Số điện thoại người ở cùng theo cùng định dạng với số điện thoại tài khoản.
        RuleForEach(x => x.Occupants).NotNull().ChildRules(occupant =>
        {
            occupant.RuleFor(o => o.FullName).NotEmpty();
            occupant.RuleFor(o => o.PhoneNumber).MaximumLength(20);
        });
    }
}

public class CreateContractRequestValidator : AbstractValidator<CreateContractRequest>
{
    public CreateContractRequestValidator()
    {
        Include(new ContractTermsRequestValidator());
        RuleFor(x => x.RentalRequestId).NotNull();
    }
}

public class UpdateContractRequestValidator : AbstractValidator<UpdateContractRequest>
{
    public UpdateContractRequestValidator()
    {
        Include(new ContractTermsRequestValidator());
    }
}

public class RequestContractChangesRequestValidator : AbstractValidator<RequestContractChangesRequest>
{
    public RequestContractChangesRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty();
    }
}

public class CancelContractRequestValidator : AbstractValidator<CancelContractRequest>
{
    public CancelContractRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty();
    }
}

/// <summary>Thời điểm nhận cọc sau thời điểm hiện tại là quy tắc nghiệp vụ, trả 422 ở ContractService.</summary>
public class ConfirmDepositRequestValidator : AbstractValidator<ConfirmDepositRequest>
{
    public ConfirmDepositRequestValidator()
    {
        RuleFor(x => x.ReceivedAt).NotNull();
        RuleFor(x => x.Method).NotNull()
            .Must(m => m is null || PaymentMethods.Manual.Contains(m.Value))
            .WithMessage("Hình thức chỉ được là tiền mặt hoặc chuyển khoản.");
    }
}

/// <summary>Số tiền hoàn và lý do giữ lại cọc phụ thuộc bên hủy, kiểm tra ở ContractService (422).</summary>
public class RefundDepositRequestValidator : AbstractValidator<RefundDepositRequest>
{
    public RefundDepositRequestValidator()
    {
        RuleFor(x => x.RefundedAt).NotNull();
        RuleFor(x => x.RefundMethod).NotNull()
            .Must(m => m is null || PaymentMethods.Manual.Contains(m.Value))
            .WithMessage("Hình thức chỉ được là tiền mặt hoặc chuyển khoản.");

        // Số đồng nguyên, như mọi số tiền client gửi lên (api-design mục 1).
        RuleFor(x => x.Amount).PrecisionScale(12, 0, true);
    }
}

public class InitialMeterReadingsRequestValidator : AbstractValidator<InitialMeterReadingsRequest>
{
    public InitialMeterReadingsRequestValidator()
    {
        RuleFor(x => x.InitialElectricityIndex).NotNull().GreaterThanOrEqualTo(0).PrecisionScale(12, 2, true);
        RuleFor(x => x.InitialWaterIndex).NotNull().GreaterThanOrEqualTo(0).PrecisionScale(12, 2, true);
    }
}
