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

/// <summary>Người dùng trong khiếu nại, chỉ để hiển thị tên: hai bên ở danh sách, Admin ở chi tiết.</summary>
public record ComplaintUserResponse(long Id, string FullName);

/// <summary>Dòng trong danh sách khiếu nại của Admin. <see cref="Accused"/> null khi không có người bị khiếu nại.</summary>
public record AdminComplaintListItemResponse(
    long Id,
    ComplaintCategory Category,
    ComplaintTargetType TargetType,
    long TargetId,
    string TargetLabel,
    ComplaintStatus Status,
    DateTimeOffset CreatedAt,
    ComplaintUserResponse Complainant,
    ComplaintUserResponse? Accused);

/// <summary>
/// Người gửi khiếu nại. <see cref="IsListingSuspended"/> chỉ có khi là Chủ trọ: đang bị cấm đăng tin (FR-167).
/// </summary>
public record ComplainantResponse(
    long Id,
    string FullName,
    string Email,
    string Role,
    bool IsLocked,
    bool? IsListingSuspended);

/// <summary>
/// Người bị khiếu nại. <see cref="IsListingSuspended"/> và <see cref="HasOpenObligations"/> chỉ có khi là Chủ trọ;
/// <see cref="HasOpenObligations"/> true thì Thu hồi vai trò sẽ bị từ chối (FR-168).
/// </summary>
public record AccusedResponse(
    long Id,
    string FullName,
    string Email,
    string Role,
    bool IsLocked,
    bool? IsListingSuspended,
    bool? HasOpenObligations);

/// <summary>Như <see cref="ComplaintSupplementResponse"/>, thêm Admin đã yêu cầu.</summary>
public record AdminComplaintSupplementResponse(
    long Id,
    string RequestNote,
    DateTimeOffset RequestedAt,
    ComplaintUserResponse RequestedBy,
    string? ResponseText,
    DateTimeOffset? RespondedAt,
    IReadOnlyList<ComplaintImageResponse> Images);

/// <summary>
/// Chi tiết khiếu nại cho Admin: như <see cref="ComplaintDetailResponse"/>, thêm hai bên, Admin đã thao tác và trạng
/// thái hiển thị của phòng liên kết. Không có nội dung bản ghi liên kết (BR-24).
/// </summary>
public record AdminComplaintDetailResponse(
    long Id,
    ComplaintCategory Category,
    string Description,
    ComplaintStatus Status,
    ComplaintTargetType TargetType,
    long TargetId,
    string TargetLabel,
    RoomVisibilityStatus? TargetRoomVisibilityStatus,
    ComplainantResponse Complainant,
    AccusedResponse? Accused,
    DateTimeOffset CreatedAt,
    DateTimeOffset? AcceptedAt,
    ComplaintUserResponse? AcceptedBy,
    IReadOnlyList<ComplaintImageResponse> Images,
    IReadOnlyList<AdminComplaintSupplementResponse> Supplements,
    DateTimeOffset? SupplementDeadline,
    string? ResolutionNote,
    IReadOnlyList<ComplaintResolutionAction>? ResolutionActions,
    DateTimeOffset? ResolvedAt,
    ComplaintUserResponse? ResolvedBy,
    DateTimeOffset? ClosedAt);

/// <summary>Admin yêu cầu người gửi bổ sung thông tin.</summary>
public record RequestComplaintInfoRequest(string Note);

/// <summary>Admin bác bỏ khiếu nại.</summary>
public record RejectComplaintRequest(string Reason);

/// <summary>
/// Admin xử lý khiếu nại: kết luận và ít nhất một biện pháp. <see cref="Actions"/> khai báo nullable để thiếu trường
/// thì validator trả 400.
/// </summary>
public record ResolveComplaintRequest(string Note, IReadOnlyList<ComplaintResolutionAction>? Actions);

/// <summary>
/// Bản ghi liên kết của khiếu nại đang mở, Admin đọc theo BR-24 — chỉ các trường đúng với đối tượng có giá trị. Không
/// có <c>paymentQr</c>, tài khoản ngân hàng của Chủ trọ (BR-26), và <c>path</c> của ảnh là null.
/// <see cref="RoommateProfile"/> null khi chủ hồ sơ đã xóa hồ sơ.
/// </summary>
public record ComplaintTargetResponse(
    ComplaintTargetType TargetType,
    long TargetId,
    RoomResponse? Room,
    ContractDetailResponse? Contract,
    InvoiceDetailResponse? Invoice,
    MaintenanceRequestDetailResponse? MaintenanceRequest,
    RoommateProfilePublicResponse? RoommateProfile);
