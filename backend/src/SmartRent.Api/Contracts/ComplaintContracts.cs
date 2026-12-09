using SmartRent.Domain.Enums;

namespace SmartRent.Api.Contracts;

/// <summary>
/// Người thuê hoặc Chủ trọ gửi khiếu nại — api-design mục 19. <see cref="TargetType"/>, <see cref="TargetId"/> và
/// <see cref="Category"/> khai báo nullable để thiếu trường thì validator trả 400, thay vì nhận giá trị mặc định.
/// Người bị khiếu nại do server suy ra, client không gửi.
/// </summary>
public record SubmitComplaintRequest(
    ComplaintTargetType? TargetType,
    long? TargetId,
    ComplaintCategory? Category,
    string Description,
    IReadOnlyList<string>? ImagePaths);

/// <summary>Người gửi bổ sung thông tin cho lần Admin yêu cầu đang chờ.</summary>
public record SupplementComplaintRequest(string ResponseText, IReadOnlyList<string>? ImagePaths);

/// <summary>Dòng trong danh sách khiếu nại của người gửi.</summary>
public record ComplaintListItemResponse(
    long Id,
    ComplaintCategory Category,
    ComplaintTargetType TargetType,
    long TargetId,
    string TargetLabel,
    ComplaintStatus Status,
    DateTimeOffset CreatedAt);

/// <summary>Ảnh khiếu nại — URL có chữ ký, hết hạn sau 1 giờ.</summary>
public record ComplaintImageResponse(string Url);

/// <summary>Một lần Admin yêu cầu bổ sung và phần người gửi đã bổ sung (null khi chưa bổ sung).</summary>
public record ComplaintSupplementResponse(
    long Id,
    string RequestNote,
    DateTimeOffset RequestedAt,
    string? ResponseText,
    DateTimeOffset? RespondedAt,
    IReadOnlyList<ComplaintImageResponse> Images);

/// <summary>
/// Chi tiết khiếu nại cho người gửi. <see cref="Images"/> là ảnh gửi lúc tạo; ảnh của từng lần bổ sung nằm trong
/// <see cref="Supplements"/>. Không có tên hay email của Admin.
/// </summary>
public record ComplaintDetailResponse(
    long Id,
    ComplaintCategory Category,
    string Description,
    ComplaintStatus Status,
    ComplaintTargetType TargetType,
    long TargetId,
    string TargetLabel,
    DateTimeOffset CreatedAt,
    DateTimeOffset? AcceptedAt,
    IReadOnlyList<ComplaintImageResponse> Images,
    IReadOnlyList<ComplaintSupplementResponse> Supplements,
    DateTimeOffset? SupplementDeadline,
    string? ResolutionNote,
    IReadOnlyList<ComplaintResolutionAction>? ResolutionActions,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset? ClosedAt);
