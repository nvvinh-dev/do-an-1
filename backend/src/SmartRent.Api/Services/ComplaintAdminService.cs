using Microsoft.EntityFrameworkCore;
using Npgsql;
using SmartRent.Api.Contracts;
using SmartRent.Domain;
using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;
using SmartRent.Infrastructure.Identity;
using SmartRent.Infrastructure.Persistence;
using SmartRent.Infrastructure.Storage;

namespace SmartRent.Api.Services;

/// <summary>
/// Khiếu nại phía Admin — BP-13, FR-161, FR-162, FR-165, FR-169, FR-170, api-design mục 19: danh sách, chi tiết, tiếp
/// nhận, yêu cầu bổ sung và bác bỏ. Ba thao tác này không ghi audit_logs (FR-170).
/// </summary>
public class ComplaintAdminService
{
    private static readonly TimeSpan PrivateFileUrlLifetime = TimeSpan.FromHours(1);

    private const string NotFoundMessage = "Không tìm thấy khiếu nại.";

    private const string ChangedMeanwhileMessage =
        "Khiếu nại vừa được thay đổi bởi một thao tác khác. Hãy tải lại và thử lại.";

    private readonly AppDbContext _db;
    private readonly Notifier _notifier;
    private readonly IFileStorage _fileStorage;
    private readonly ComplaintTargetLabelBuilder _labels;
    private readonly UserAdminService _userAdmin;

    public ComplaintAdminService(
        AppDbContext db,
        Notifier notifier,
        IFileStorage fileStorage,
        ComplaintTargetLabelBuilder labels,
        UserAdminService userAdmin)
    {
        _db = db;
        _notifier = notifier;
        _fileStorage = fileStorage;
        _labels = labels;
        _userAdmin = userAdmin;
    }

    /// <summary>FR-161: mọi khiếu nại, lọc theo trạng thái, loại vi phạm, loại đối tượng; mới gửi trước.</summary>
    public async Task<PagedResponse<AdminComplaintListItemResponse>> ListAsync(
        ComplaintStatus? status,
        ComplaintCategory? category,
        ComplaintTargetType? targetType,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Complaints.AsNoTracking();

        if (status is not null)
        {
            query = query.Where(c => c.Status == status);
        }

        if (category is not null)
        {
            query = query.Where(c => c.Category == category);
        }

        if (targetType is not null)
        {
            query = query.Where(c => c.TargetType == targetType);
        }

        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.Category,
                c.TargetType,
                c.TargetId,
                c.Status,
                c.CreatedAt,
                c.ComplainantUserId,
                c.AccusedUserId
            })
            .ToListAsync(cancellationToken);

        var labels = await _labels.BuildAsync(rows.Select(r => (r.TargetType, r.TargetId)), cancellationToken);

        var users = await LoadUsersAsync(
            rows.SelectMany(r => new[] { r.ComplainantUserId, r.AccusedUserId }), cancellationToken);

        var items = rows
            .Select(r => new AdminComplaintListItemResponse(
                r.Id,
                r.Category,
                r.TargetType,
                r.TargetId,
                labels[(r.TargetType, r.TargetId)],
                r.Status,
                r.CreatedAt,
                NameOf(users, r.ComplainantUserId)!,
                NameOf(users, r.AccusedUserId)))
            .ToList();

        return new PagedResponse<AdminComplaintListItemResponse>(
            items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    /// <summary>
    /// FR-161: chi tiết khiếu nại kèm người gửi và người bị khiếu nại. Không trả nội dung bản ghi liên kết (BR-24) nên
    /// không ghi nhật ký.
    /// </summary>
    public async Task<ServiceResult<AdminComplaintDetailResponse>> GetDetailAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints
            .AsNoTracking()
            .Include(c => c.Supplements)
            .Include(c => c.Images)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (complaint is null)
        {
            return ServiceResult<AdminComplaintDetailResponse>.Fail(StatusCodes.Status404NotFound, NotFoundMessage);
        }

        var label = await LabelOfAsync(complaint, cancellationToken);

        RoomVisibilityStatus? roomVisibility = complaint.TargetType == ComplaintTargetType.Room
            ? await _db.Rooms
                .Where(r => r.Id == complaint.TargetId)
                .Select(r => (RoomVisibilityStatus?)r.VisibilityStatus)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var users = await LoadUsersAsync(
            [
                complaint.ComplainantUserId,
                complaint.AccusedUserId,
                complaint.AcceptedByUserId,
                complaint.ResolvedByUserId,
                .. complaint.Supplements.Select(s => (long?)s.RequestedByUserId)
            ],
            cancellationToken);

        var complainant = users[complaint.ComplainantUserId];
        var accused = complaint.AccusedUserId is { } accusedId ? users[accusedId] : null;

        bool? accusedHasOpenObligations = accused is { IsLandlord: true }
            ? await _userAdmin.HasOpenLandlordObligationsAsync(accused.Id, cancellationToken)
            : null;

        // Ảnh khiếu nại nằm ở bucket riêng tư: chỉ người gửi và Admin xem, qua URL có chữ ký (FR-159).
        var urls = await Task.WhenAll(complaint.Images.Select(async image => (
            image,
            url: await _fileStorage.CreateSignedUrlAsync(image.Url, PrivateFileUrlLifetime, cancellationToken))));

        List<ComplaintImageResponse> ImagesOf(long? supplementId)
            => urls
                .Where(x => x.image.ComplaintSupplementId == supplementId)
                .OrderBy(x => x.image.DisplayOrder)
                .Select(x => new ComplaintImageResponse(x.url))
                .ToList();

        var supplements = complaint.Supplements
            .OrderBy(s => s.RequestedAt)
            .ThenBy(s => s.Id)
            .Select(s => new AdminComplaintSupplementResponse(
                s.Id,
                s.RequestNote,
                s.RequestedAt,
                NameOf(users, s.RequestedByUserId)!,
                s.ResponseText,
                s.RespondedAt,
                ImagesOf(s.Id)))
            .ToList();

        return ServiceResult<AdminComplaintDetailResponse>.Ok(new AdminComplaintDetailResponse(
            complaint.Id,
            complaint.Category,
            complaint.Description,
            complaint.Status,
            complaint.TargetType,
            complaint.TargetId,
            label,
            roomVisibility,
            new ComplainantResponse(
                complainant.Id,
                complainant.FullName,
                complainant.Email,
                complainant.Role,
                complainant.IsLocked,
                complainant.IsLandlord ? complainant.IsListingSuspended : null),
            accused is null
                ? null
                : new AccusedResponse(
                    accused.Id,
                    accused.FullName,
                    accused.Email,
                    accused.Role,
                    accused.IsLocked,
                    accused.IsLandlord ? accused.IsListingSuspended : null,
                    accusedHasOpenObligations),
            complaint.CreatedAt,
            complaint.AcceptedAt,
            NameOf(users, complaint.AcceptedByUserId),
            ImagesOf(null),
            supplements,
            complaint.SupplementDeadline,
            complaint.ResolutionNote,
            complaint.ResolutionActions,
            complaint.ResolvedAt,
            NameOf(users, complaint.ResolvedByUserId),
            complaint.ClosedAt));
    }

    /// <summary>FR-161: ChoXuLy → DangXemXet. Người gửi và người bị khiếu nại (nếu có) nhận thông báo.</summary>
    public async Task<ServiceResult> AcceptAsync(
        long adminUserId,
        long id,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (complaint is null)
        {
            return ServiceResult.Fail(StatusCodes.Status404NotFound, NotFoundMessage);
        }

        if (!complaint.CanAccept)
        {
            return ServiceResult.Fail(
                StatusCodes.Status409Conflict, "Chỉ tiếp nhận được khiếu nại đang chờ xử lý.");
        }

        complaint.Accept(adminUserId, DateTimeOffset.UtcNow);

        NotifyComplainant(
            complaint,
            "KhieuNaiDuocTiepNhan",
            "Khiếu nại đã được tiếp nhận",
            $"Khiếu nại #{complaint.Id} ({await LabelOfAsync(complaint, cancellationToken)}) đã được Admin tiếp nhận " +
            "và đang xem xét.");

        // Không nêu bản ghi liên kết: hợp đồng, hóa đơn, sự cố chỉ có hai bên nên sẽ lộ người gửi (FR-159).
        NotifyAccused(
            complaint,
            "KhieuNaiLienQuanDuocTiepNhan",
            "Có khiếu nại liên quan tới bạn",
            "Admin đang xem xét một khiếu nại liên quan tới bạn. Bạn sẽ nhận thông báo khi có kết quả.");

        return await SaveAsync(cancellationToken);
    }

    /// <summary>FR-162: DangXemXet → ChoBoSung; người gửi có 168 giờ để bổ sung.</summary>
    public async Task<ServiceResult> RequestInfoAsync(
        long adminUserId,
        long id,
        string note,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (complaint is null)
        {
            return ServiceResult.Fail(StatusCodes.Status404NotFound, NotFoundMessage);
        }

        if (!complaint.CanRequestInfo)
        {
            return ServiceResult.Fail(
                StatusCodes.Status409Conflict, "Chỉ yêu cầu bổ sung được khiếu nại đang xem xét.");
        }

        var supplement = complaint.RequestInfo(note.Trim(), adminUserId, DateTimeOffset.UtcNow);
        var deadline = VietnamTime.ToVietnamTime(supplement.Deadline);

        NotifyComplainant(
            complaint,
            "KhieuNaiCanBoSung",
            "Khiếu nại cần bổ sung thông tin",
            $"Admin yêu cầu bạn bổ sung thông tin cho khiếu nại #{complaint.Id} " +
            $"({await LabelOfAsync(complaint, cancellationToken)}): “{supplement.RequestNote}”. " +
            $"Hãy bổ sung trước {deadline:HH:mm} ngày {deadline:dd/MM/yyyy}, quá hạn khiếu nại sẽ tự đóng.");

        return await SaveAsync(cancellationToken);
    }

    /// <summary>FR-165: DangXemXet → BacBo kèm lý do. Người gửi và người bị khiếu nại (nếu có) nhận kết quả.</summary>
    public async Task<ServiceResult> RejectAsync(
        long adminUserId,
        long id,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (complaint is null)
        {
            return ServiceResult.Fail(StatusCodes.Status404NotFound, NotFoundMessage);
        }

        if (!complaint.CanReject)
        {
            return ServiceResult.Fail(
                StatusCodes.Status409Conflict, "Chỉ bác bỏ được khiếu nại đang xem xét.");
        }

        complaint.Reject(reason.Trim(), adminUserId, DateTimeOffset.UtcNow);

        NotifyComplainant(
            complaint,
            "KhieuNaiCoKetQua",
            "Khiếu nại bị bác bỏ",
            $"Khiếu nại #{complaint.Id} ({await LabelOfAsync(complaint, cancellationToken)}) bị bác bỏ. " +
            $"Lý do: {complaint.ResolutionNote}");

        NotifyAccused(
            complaint,
            "KhieuNaiLienQuanCoKetQua",
            "Khiếu nại liên quan tới bạn đã có kết quả",
            "Admin đã bác bỏ khiếu nại liên quan tới bạn, không áp dụng biện pháp nào với bạn. " +
            $"Kết luận: {complaint.ResolutionNote}");

        return await SaveAsync(cancellationToken);
    }

    private void NotifyComplainant(Complaint complaint, string eventType, string title, string content)
        => _notifier.Notify(
            complaint.ComplainantUserId, eventType, title, content, nameof(Complaint), complaint.Id);

    /// <summary>
    /// Người bị khiếu nại không xem được khiếu nại, nên thông báo không dẫn tới bản ghi nào (database-design mục 7.3).
    /// </summary>
    private void NotifyAccused(Complaint complaint, string eventType, string title, string content)
    {
        if (complaint.AccusedUserId is { } accusedUserId)
        {
            _notifier.Notify(accusedUserId, eventType, title, content);
        }
    }

    private async Task<string> LabelOfAsync(Complaint complaint, CancellationToken cancellationToken)
        => (await _labels.BuildAsync([(complaint.TargetType, complaint.TargetId)], cancellationToken))
            [(complaint.TargetType, complaint.TargetId)];

    /// <summary>
    /// Hai thao tác cùng lúc trên một khiếu nại: bên lưu sau nhận 409 (FR-170). Thường là xmin; hai Admin cùng yêu cầu
    /// bổ sung còn có thể vướng unique index "một lần yêu cầu đang chờ" trước.
    /// </summary>
    private async Task<ServiceResult> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex) when (
            ex is DbUpdateConcurrencyException
            || ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return ServiceResult.Fail(StatusCodes.Status409Conflict, ChangedMeanwhileMessage);
        }
    }

    /// <summary>Tài khoản kèm vai trò, lấy bằng một truy vấn; mỗi tài khoản có đúng một vai trò.</summary>
    private async Task<IReadOnlyDictionary<long, UserRow>> LoadUsersAsync(
        IEnumerable<long?> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds.OfType<long>().Distinct().ToList();

        return await (from user in _db.Users.AsNoTracking()
                      join userRole in _db.UserRoles on user.Id equals userRole.UserId
                      join role in _db.Roles on userRole.RoleId equals role.Id
                      where ids.Contains(user.Id)
                      select new UserRow(
                          user.Id,
                          user.FullName,
                          user.Email!,
                          role.Name!,
                          user.IsLocked,
                          user.ListingSuspendedAt != null))
            .ToDictionaryAsync(u => u.Id, cancellationToken);
    }

    private static ComplaintUserResponse? NameOf(IReadOnlyDictionary<long, UserRow> users, long? userId)
        => userId is { } id ? new ComplaintUserResponse(id, users[id].FullName) : null;

    private sealed record UserRow(
        long Id,
        string FullName,
        string Email,
        string Role,
        bool IsLocked,
        bool IsListingSuspended)
    {
        public bool IsLandlord => Role == AppRoles.Landlord;
    }
}
