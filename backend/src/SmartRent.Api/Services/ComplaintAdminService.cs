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
/// Khiếu nại phía Admin — BP-13, FR-161, FR-162, FR-165, FR-169, FR-170, api-design mục 19: danh sách, chi tiết, đọc bản
/// ghi liên kết (FR-164), tiếp nhận, yêu cầu bổ sung, bác bỏ và xử lý (FR-166). Tiếp nhận, yêu cầu bổ sung và bác bỏ
/// không ghi audit_logs (FR-170).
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
    private readonly ComplaintTargetBuilder _targets;
    private readonly AuditLogger _auditLogger;
    private readonly UserAdminService _userAdmin;
    private readonly PropertyService _properties;

    public ComplaintAdminService(
        AppDbContext db,
        Notifier notifier,
        IFileStorage fileStorage,
        ComplaintTargetLabelBuilder labels,
        ComplaintTargetBuilder targets,
        AuditLogger auditLogger,
        UserAdminService userAdmin,
        PropertyService properties)
    {
        _db = db;
        _notifier = notifier;
        _fileStorage = fileStorage;
        _labels = labels;
        _targets = targets;
        _auditLogger = auditLogger;
        _userAdmin = userAdmin;
        _properties = properties;
    }

    /// <summary>
    /// FR-161: mọi khiếu nại, lọc theo trạng thái (không có trạng thái nào là lấy hết), loại vi phạm, loại đối tượng; mới
    /// gửi trước.
    /// </summary>
    public async Task<PagedResponse<AdminComplaintListItemResponse>> ListAsync(
        IReadOnlyCollection<ComplaintStatus> statuses,
        ComplaintCategory? category,
        ComplaintTargetType? targetType,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Complaints.AsNoTracking();

        if (statuses.Count > 0)
        {
            query = query.Where(c => statuses.Contains(c.Status));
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

    /// <summary>
    /// FR-164, BR-24: nội dung bản ghi liên kết, chỉ khi khiếu nại đang xem xét hoặc chờ bổ sung còn trong hạn. Nhật ký
    /// lưu trước khi trả dữ liệu: không ghi được nhật ký thì không đọc được.
    /// </summary>
    public async Task<ServiceResult<ComplaintTargetResponse>> GetTargetAsync(
        long adminUserId,
        long id,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints
            .AsNoTracking()
            .Include(c => c.Supplements)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (complaint is null)
        {
            return ServiceResult<ComplaintTargetResponse>.Fail(StatusCodes.Status404NotFound, NotFoundMessage);
        }

        if (!complaint.CanViewTarget(DateTimeOffset.UtcNow))
        {
            return ServiceResult<ComplaintTargetResponse>.Fail(
                StatusCodes.Status409Conflict,
                "Chỉ đọc được dữ liệu liên kết khi khiếu nại đang xem xét hoặc chờ bổ sung còn trong hạn.");
        }

        var target = await _targets.BuildAsync(complaint, cancellationToken);

        _auditLogger.Write(
            adminUserId,
            "XemDuLieuKhieuNai",
            nameof(Complaint),
            complaint.Id,
            newValue: new { TargetType = complaint.TargetType.ToString(), complaint.TargetId });

        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ComplaintTargetResponse>.Ok(target);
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

    /// <summary>
    /// FR-166: DangXemXet → DaXuLy kèm kết luận và biện pháp. Mọi biện pháp chỉ sửa DbContext, lưu bằng đúng một
    /// SaveChanges ở cuối: một biện pháp bị từ chối thì không có gì thay đổi. Mở transaction từ đầu để biện pháp khóa
    /// được dòng phòng trước khi đọc.
    /// </summary>
    public async Task<ServiceResult> ResolveAsync(
        long adminUserId,
        long id,
        string note,
        IReadOnlyList<ComplaintResolutionAction> actions,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var complaint = await _db.Complaints.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (complaint is null)
        {
            return ServiceResult.Fail(StatusCodes.Status404NotFound, NotFoundMessage);
        }

        if (!complaint.CanResolve)
        {
            return ServiceResult.Fail(StatusCodes.Status409Conflict, "Chỉ xử lý được khiếu nại đang xem xét.");
        }

        var users = await LoadUsersAsync([complaint.AccusedUserId], cancellationToken);
        var accusedIsLandlord = complaint.AccusedUserId is { } accusedId && users[accusedId].IsLandlord;

        if (complaint.FirstInapplicableAction(actions, accusedIsLandlord) is { } inapplicable)
        {
            return ServiceResult.Fail(
                StatusCodes.Status422UnprocessableEntity,
                $"Biện pháp “{ActionLabel(inapplicable)}” không áp dụng được cho khiếu nại này.");
        }

        if (Complaint.HasConflictingActions(actions))
        {
            return ServiceResult.Fail(
                StatusCodes.Status422UnprocessableEntity,
                "Chỉ chọn được một trong ba biện pháp Ẩn tin, Gỡ ẩn tin, Gỡ ẩn mọi tin.");
        }

        // Khóa khu trọ rồi phòng một lần trước mọi biện pháp: Ẩn tin chỉ khóa phòng, nên chạy trước Thu hồi vai trò thì
        // thành khóa phòng rồi mới tới khu trọ, có thể chờ vòng tròn với Chủ trọ đang lưu trữ khu trọ (PropertyRowLocks).
        // Khiếu nại không có người bị khiếu nại là của Chủ trọ với phòng của mình (FR-157).
        var roomLandlordId = complaint.AccusedUserId ?? complaint.ComplainantUserId;

        if (Complaint.TouchesRooms(actions))
        {
            await _db.LockPropertiesAndRoomsOfLandlordAsync(roomLandlordId, cancellationToken);
        }

        // Đọc vai trò sau khi giữ khóa: lượt thu hồi vai trò chạy song song thì xong hẳn rồi mới đọc tới đây (FR-168).
        if (Complaint.UnhidesRooms(actions)
            && !(await LoadUsersAsync([roomLandlordId], cancellationToken))[roomLandlordId].IsLandlord)
        {
            return ServiceResult.Fail(
                StatusCodes.Status422UnprocessableEntity,
                "Chủ trọ của phòng đã bị thu hồi vai trò, không gỡ ẩn tin được.");
        }

        var trimmedNote = note.Trim();

        // Theo thứ tự khai báo của enum, để kết quả không phụ thuộc thứ tự Admin chọn: thu hồi vai trò chạy sau cùng, khi
        // ẩn tin đã làm xong phần của mình.
        foreach (var action in actions.Order())
        {
            var result = await ApplyActionAsync(complaint, action, trimmedNote, adminUserId, cancellationToken);

            if (!result.Succeeded)
            {
                return result;
            }
        }

        complaint.Resolve(trimmedNote, actions, adminUserId, DateTimeOffset.UtcNow);

        var measures = string.Join(", ", actions.Select(ActionLabel));

        NotifyComplainant(
            complaint,
            "KhieuNaiCoKetQua",
            "Khiếu nại đã được xử lý",
            $"Khiếu nại #{complaint.Id} ({await LabelOfAsync(complaint, cancellationToken)}) đã được xử lý. " +
            $"Biện pháp: {measures}. Kết luận: {complaint.ResolutionNote}");

        NotifyAccused(
            complaint,
            "KhieuNaiLienQuanCoKetQua",
            "Khiếu nại liên quan tới bạn đã có kết quả",
            "Admin đã xử lý khiếu nại liên quan tới bạn. " +
            $"Biện pháp áp dụng: {measures}. Kết luận: {complaint.ResolutionNote}");

        var saved = await SaveAsync(cancellationToken);

        if (saved.Succeeded)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return saved;
    }

    /// <summary>
    /// Một biện pháp của <see cref="ResolveAsync"/>: chỉ sửa DbContext, không lưu. Đã qua
    /// <see cref="Complaint.FirstInapplicableAction"/> nên biện pháp nhắm vào người bị khiếu nại luôn có người đó.
    /// </summary>
    private async Task<ServiceResult> ApplyActionAsync(
        Complaint complaint,
        ComplaintResolutionAction action,
        string note,
        long adminUserId,
        CancellationToken cancellationToken)
    {
        switch (action)
        {
            case ComplaintResolutionAction.CanhCao:
                _auditLogger.Write(
                    adminUserId,
                    "CanhCaoTaiKhoan",
                    nameof(AppUser),
                    complaint.AccusedUserId!.Value,
                    newValue: new { ComplaintId = complaint.Id, Note = note });
                return ServiceResult.Ok();

            case ComplaintResolutionAction.AnTin:
                return await _properties.ApplyAdminHideRoomAsync(
                    adminUserId, complaint.TargetId, complaint.Id, cancellationToken);

            case ComplaintResolutionAction.GoAnTin:
                return await _properties.ApplyAdminUnhideRoomAsync(
                    adminUserId, complaint.TargetId, complaint.Id, cancellationToken);

            case ComplaintResolutionAction.AnMoiTin:
                return await ApplyListingSuspensionAsync(
                    adminUserId, complaint.AccusedUserId!.Value, complaint.Id, cancellationToken);

            case ComplaintResolutionAction.GoAnMoiTin:
                return await ApplyListingUnsuspensionAsync(
                    adminUserId, complaint.ComplainantUserId, complaint.Id, cancellationToken);

            case ComplaintResolutionAction.KhoaTaiKhoan:
                return await _userAdmin.ApplyLockAsync(
                    adminUserId, complaint.AccusedUserId!.Value, note, complaint.Id, cancellationToken);

            case ComplaintResolutionAction.ThuHoiVaiTroChuTro:
                return await _userAdmin.ApplyLandlordRevocationAsync(
                    adminUserId, complaint.AccusedUserId!.Value, complaint.Id, cancellationToken);

            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, "Biện pháp chưa khai báo.");
        }
    }

    /// <summary>
    /// FR-167, Ẩn mọi tin: cấm Chủ trọ đăng tin và ẩn mọi phòng; đang bị cấm trả 409. Đọc lệnh cấm sau khi
    /// <see cref="ResolveAsync"/> đã khóa khu trọ, nên hai khiếu nại cùng ẩn mọi tin thì chỉ một lần thành công.
    /// </summary>
    private async Task<ServiceResult> ApplyListingSuspensionAsync(
        long adminUserId,
        long landlordUserId,
        long complaintId,
        CancellationToken cancellationToken)
    {
        var landlord = await _db.Users.FirstAsync(u => u.Id == landlordUserId, cancellationToken);

        if (landlord.ListingSuspendedAt is not null)
        {
            return ServiceResult.Fail(StatusCodes.Status409Conflict, "Chủ trọ đang bị cấm đăng tin.");
        }

        landlord.ListingSuspendedAt = DateTimeOffset.UtcNow;

        _auditLogger.Write(
            adminUserId,
            "CamDangTin",
            nameof(AppUser),
            landlordUserId,
            newValue: new { ComplaintId = complaintId, landlord.ListingSuspendedAt });

        await _properties.ApplyAdminHideAllRoomsAsync(adminUserId, landlordUserId, complaintId, cancellationToken);

        return ServiceResult.Ok();
    }

    /// <summary>FR-167, Gỡ ẩn mọi tin: bỏ lệnh cấm đăng tin và gỡ ẩn mọi phòng; không bị cấm vẫn nhận.</summary>
    private async Task<ServiceResult> ApplyListingUnsuspensionAsync(
        long adminUserId,
        long landlordUserId,
        long complaintId,
        CancellationToken cancellationToken)
    {
        var landlord = await _db.Users.FirstAsync(u => u.Id == landlordUserId, cancellationToken);

        if (landlord.ListingSuspendedAt is { } listingSuspendedAt)
        {
            landlord.ListingSuspendedAt = null;

            _auditLogger.Write(
                adminUserId,
                "GoCamDangTin",
                nameof(AppUser),
                landlordUserId,
                new { ListingSuspendedAt = listingSuspendedAt },
                new { ComplaintId = complaintId });
        }

        await _properties.ApplyAdminUnhideAllRoomsAsync(adminUserId, landlordUserId, complaintId, cancellationToken);

        return ServiceResult.Ok();
    }

    private static string ActionLabel(ComplaintResolutionAction action) => action switch
    {
        ComplaintResolutionAction.CanhCao => "Cảnh cáo",
        ComplaintResolutionAction.AnTin => "Ẩn tin",
        ComplaintResolutionAction.GoAnTin => "Gỡ ẩn tin",
        ComplaintResolutionAction.AnMoiTin => "Ẩn mọi tin",
        ComplaintResolutionAction.GoAnMoiTin => "Gỡ ẩn mọi tin",
        ComplaintResolutionAction.KhoaTaiKhoan => "Khóa tài khoản",
        ComplaintResolutionAction.ThuHoiVaiTroChuTro => "Thu hồi vai trò Chủ trọ",
        _ => action.ToString()
    };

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
