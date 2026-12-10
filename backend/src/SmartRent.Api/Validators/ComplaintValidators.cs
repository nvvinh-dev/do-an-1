using FluentValidation;
using SmartRent.Api.Contracts;
using SmartRent.Domain.Entities;

namespace SmartRent.Api.Validators;

/// <summary>
/// Chỉ kiểm tra định dạng (api-design mục 19). Quyền khiếu nại đối tượng, khiếu nại đang mở trùng và ảnh do chính
/// người gửi tải lên là quy tắc nghiệp vụ, kiểm ở ComplaintService. Độ dài tính sau khi bỏ khoảng trắng hai đầu, vì
/// server lưu bản đã bỏ.
/// </summary>
public class SubmitComplaintRequestValidator : AbstractValidator<SubmitComplaintRequest>
{
    public SubmitComplaintRequestValidator()
    {
        RuleFor(x => x.TargetType).NotNull().IsInEnum();
        RuleFor(x => x.TargetId).NotNull().GreaterThan(0);
        RuleFor(x => x.Category).NotNull().IsInEnum();
        RuleFor(x => x.Description)
            .NotEmpty()
            .Must(d => d is null || d.Trim().Length <= 2000)
            .WithMessage("Mô tả tối đa 2000 ký tự.");
        RuleFor(x => x.ImagePaths!.Count)
            .LessThanOrEqualTo(Complaint.MaxImages)
            .When(x => x.ImagePaths is not null)
            .WithName("imagePaths")
            .WithMessage($"Tối đa {Complaint.MaxImages} ảnh.");
        RuleForEach(x => x.ImagePaths).NotEmpty();
    }
}

/// <summary>Mỗi lần bổ sung thêm từ 0 tới 5 ảnh (database-design mục 12.3).</summary>
public class SupplementComplaintRequestValidator : AbstractValidator<SupplementComplaintRequest>
{
    public SupplementComplaintRequestValidator()
    {
        RuleFor(x => x.ResponseText)
            .NotEmpty()
            .Must(t => t is null || t.Trim().Length <= 2000)
            .WithMessage("Nội dung bổ sung tối đa 2000 ký tự.");
        RuleFor(x => x.ImagePaths!.Count)
            .LessThanOrEqualTo(Complaint.MaxImages)
            .When(x => x.ImagePaths is not null)
            .WithName("imagePaths")
            .WithMessage($"Tối đa {Complaint.MaxImages} ảnh.");
        RuleForEach(x => x.ImagePaths).NotEmpty();
    }
}

public class RequestComplaintInfoRequestValidator : AbstractValidator<RequestComplaintInfoRequest>
{
    public RequestComplaintInfoRequestValidator()
    {
        RuleFor(x => x.Note)
            .NotEmpty()
            .Must(n => n is null || n.Trim().Length <= 1000)
            .WithMessage("Nội dung yêu cầu bổ sung tối đa 1000 ký tự.");
    }
}

public class RejectComplaintRequestValidator : AbstractValidator<RejectComplaintRequest>
{
    public RejectComplaintRequestValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty()
            .Must(r => r is null || r.Trim().Length <= 500)
            .WithMessage("Lý do bác bỏ tối đa 500 ký tự.");
    }
}

public class ResolveComplaintRequestValidator : AbstractValidator<ResolveComplaintRequest>
{
    public ResolveComplaintRequestValidator()
    {
        RuleFor(x => x.Note)
            .NotEmpty()
            .Must(n => n is null || n.Trim().Length <= 500)
            .WithMessage("Kết luận tối đa 500 ký tự.");
        RuleFor(x => x.Actions)
            .NotEmpty()
            .WithMessage("Chọn ít nhất một biện pháp.")
            .Must(a => a is null || a.Distinct().Count() == a.Count)
            .WithMessage("Các biện pháp không được trùng nhau.");
        RuleForEach(x => x.Actions).IsInEnum();
    }
}
