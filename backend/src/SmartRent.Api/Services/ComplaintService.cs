using Microsoft.EntityFrameworkCore;
using Npgsql;
using SmartRent.Api.Contracts;
using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;
using SmartRent.Infrastructure.Persistence;
using SmartRent.Infrastructure.Storage;

namespace SmartRent.Api.Services;

/// <summary>
/// Khiếu nại phía người gửi — BP-13, FR-156 đến FR-160, FR-162 (phần bổ sung), FR-163, api-design mục 19: gửi, xem
/// khiếu nại của mình, bổ sung và tự đóng khiếu nại quá hạn bổ sung. Khiếu nại không phải của người gọi trả 404
/// (BR-04). Khiếu nại không ghi audit_logs (database-design mục 12.1).
/// </summary>
public class ComplaintService
{
    private static readonly TimeSpan PrivateFileUrlLifetime = TimeSpan.FromHours(1);

    private const string NotFoundMessage = "Không tìm thấy khiếu nại.";

    private const string TargetNotFoundMessage = "Không tìm thấy đối tượng khiếu nại.";

    private const string DuplicateOpenMessage =
        "Bạn đã có một khiếu nại đang mở cho đối tượng này. Hãy theo dõi khiếu nại đó thay vì gửi thêm.";

    private readonly AppDbContext _db;
    private readonly Notifier _notifier;
    private readonly IFileStorage _fileStorage;
    private readonly RoommateConnectionService _roommateConnections;
    private readonly ComplaintTargetLabelBuilder _labels;

    public ComplaintService(
        AppDbContext db,
        Notifier notifier,
        IFileStorage fileStorage,
        RoommateConnectionService roommateConnections,
        ComplaintTargetLabelBuilder labels)
    {
        _db = db;
        _notifier = notifier;
        _fileStorage = fileStorage;
        _roommateConnections = roommateConnections;
        _labels = labels;
    }

    /// <summary>
    /// FR-156 – FR-158: tạo khiếu nại ChoXuLy. Đối tượng người gọi không được khiếu nại trả 404, đã có khiếu nại
    /// đang mở cho đối tượng trả 409, ảnh không phải AnhKhieuNai của người gọi trả 422. Không gửi thông báo: Admin
    /// xem số khiếu nại chờ tiếp nhận ở dashboard.
    /// </summary>
    public async Task<ServiceResult<ComplaintDetailResponse>> SubmitAsync(
        long userId,
        bool asLandlord,
        SubmitComplaintRequest request,
        CancellationToken cancellationToken = default)
    {
        var targetType = request.TargetType!.Value;
        var targetId = request.TargetId!.Value;

        var target = await ResolveTargetAsync(userId, asLandlord, targetType, targetId, cancellationToken);

        if (!target.Allowed)
        {
            return ServiceResult<ComplaintDetailResponse>.Fail(StatusCodes.Status404NotFound, TargetNotFoundMessage);
        }

        var hasOpen = await _db.Complaints.AnyAsync(
            c => c.ComplainantUserId == userId
                 && c.TargetType == targetType
                 && c.TargetId == targetId
                 && (c.Status == ComplaintStatus.ChoXuLy
                     || c.Status == ComplaintStatus.DangXemXet
                     || c.Status == ComplaintStatus.ChoBoSung),
            cancellationToken);

        if (hasOpen)
        {
            return ServiceResult<ComplaintDetailResponse>.Fail(StatusCodes.Status409Conflict, DuplicateOpenMessage);
        }

        var imagePaths = request.ImagePaths ?? [];
        var imageError = await CheckImagePathsAsync(imagePaths, userId, cancellationToken);

        if (imageError is not null)
        {
            return ServiceResult<ComplaintDetailResponse>.Fail(StatusCodes.Status422UnprocessableEntity, imageError);
        }

        var complaint = Complaint.Submit(
            userId,
            targetType,
            targetId,
            target.AccusedUserId,
            request.Category!.Value,
            request.Description.Trim(),
            imagePaths,
            DateTimeOffset.UtcNow);

        _db.Complaints.Add(complaint);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Unique index có điều kiện là lớp chặn cuối khi hai request gửi cùng lúc (FR-158).
            return ServiceResult<ComplaintDetailResponse>.Fail(StatusCodes.Status409Conflict, DuplicateOpenMessage);
        }

        return await GetDetailAsync(userId, complaint.Id, cancellationToken);
    }

    /// <summary>
    /// FR-160: khiếu nại người gọi đã gửi, lọc theo trạng thái (không có trạng thái nào là lấy hết; S3 gửi ba trạng
    /// thái đang mở cho lựa chọn Đang mở), mới gửi trước.
    /// </summary>
    public async Task<PagedResponse<ComplaintListItemResponse>> ListAsync(
        long userId,
        IReadOnlyCollection<ComplaintStatus> statuses,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Complaints.AsNoTracking().Where(c => c.ComplainantUserId == userId);

        if (statuses.Count > 0)
        {
            query = query.Where(c => statuses.Contains(c.Status));
        }

        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new { c.Id, c.Category, c.TargetType, c.TargetId, c.Status, c.CreatedAt })
            .ToListAsync(cancellationToken);

        var labels = await _labels.BuildAsync(rows.Select(r => (r.TargetType, r.TargetId)), cancellationToken);

        var items = rows
            .Select(r => new ComplaintListItemResponse(
                r.Id,
                r.Category,
                r.TargetType,
                r.TargetId,
                labels[(r.TargetType, r.TargetId)],
                r.Status,
                r.CreatedAt))
            .ToList();

        return new PagedResponse<ComplaintListItemResponse>(
            items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    /// <summary>FR-160: chi tiết khiếu nại của chính người gọi; khiếu nại của người khác trả 404.</summary>
    public async Task<ServiceResult<ComplaintDetailResponse>> GetDetailAsync(
        long userId,
        long id,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints
            .AsNoTracking()
            .Include(c => c.Supplements)
            .Include(c => c.Images)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id && c.ComplainantUserId == userId, cancellationToken);

        if (complaint is null)
        {
            return ServiceResult<ComplaintDetailResponse>.Fail(StatusCodes.Status404NotFound, NotFoundMessage);
        }

        var labels = await _labels.BuildAsync([(complaint.TargetType, complaint.TargetId)], cancellationToken);

        // Ảnh khiếu nại nằm ở bucket riêng tư: URL có chữ ký sinh sau khi đã kiểm quyền xem.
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
            .Select(s => new ComplaintSupplementResponse(
                s.Id, s.RequestNote, s.RequestedAt, s.ResponseText, s.RespondedAt, ImagesOf(s.Id)))
            .ToList();

        return ServiceResult<ComplaintDetailResponse>.Ok(new ComplaintDetailResponse(
            complaint.Id,
            complaint.Category,
            complaint.Description,
            complaint.Status,
            complaint.TargetType,
            complaint.TargetId,
            labels[(complaint.TargetType, complaint.TargetId)],
            complaint.CreatedAt,
            complaint.AcceptedAt,
            ImagesOf(null),
            supplements,
            complaint.SupplementDeadline,
            complaint.ResolutionNote,
            complaint.ResolutionActions,
            complaint.ResolvedAt,
            complaint.ClosedAt));
    }

    /// <summary>
    /// FR-162: người gửi bổ sung cho lần Admin yêu cầu đang chờ, khiếu nại ChoBoSung → DangXemXet. Quá 168 giờ kể từ
    /// lần yêu cầu thì 409, dù tác vụ định kỳ chưa kịp đóng. Không gửi thông báo.
    /// </summary>
    public async Task<ServiceResult> SupplementAsync(
        long userId,
        long id,
        SupplementComplaintRequest request,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints
            .Include(c => c.Supplements)
            .FirstOrDefaultAsync(c => c.Id == id && c.ComplainantUserId == userId, cancellationToken);

        if (complaint is null)
        {
            return ServiceResult.Fail(StatusCodes.Status404NotFound, NotFoundMessage);
        }

        var now = DateTimeOffset.UtcNow;

        if (!complaint.CanSupplement(now))
        {
            return ServiceResult.Fail(
                StatusCodes.Status409Conflict,
                complaint.Status == ComplaintStatus.ChoBoSung
                    ? "Đã quá 7 ngày kể từ lần Admin yêu cầu bổ sung, không bổ sung được nữa."
                    : "Chỉ bổ sung được khiếu nại đang chờ bạn bổ sung thông tin.");
        }

        var imagePaths = request.ImagePaths ?? [];
        var imageError = await CheckImagePathsAsync(imagePaths, userId, cancellationToken);

        if (imageError is not null)
        {
            return ServiceResult.Fail(StatusCodes.Status422UnprocessableEntity, imageError);
        }

        complaint.Supplement(request.ResponseText.Trim(), imagePaths, now);

        return await SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Tác vụ định kỳ — FR-163: khiếu nại ChoBoSung mà lần đang chờ quá 168 giờ kể từ lúc yêu cầu chuyển DaDong;
    /// người gửi nhận KhieuNaiDaDong. Khiếu nại vừa được bổ sung hoặc đổi trạng thái cùng lúc thì bỏ qua.
    /// </summary>
    public async Task<int> AutoCloseAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var requestedBefore = now - Complaint.SupplementWindow;

        var ids = await _db.Complaints
            .Where(c => c.Status == ComplaintStatus.ChoBoSung
                        && c.Supplements.Any(s => s.RespondedAt == null && s.RequestedAt < requestedBefore))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var closed = 0;

        foreach (var id in ids)
        {
            // Xử lý từng khiếu nại: một khiếu nại vừa bị thao tác cùng lúc không làm hỏng cả lượt chạy.
            _db.ChangeTracker.Clear();

            var complaint = await _db.Complaints
                .Include(c => c.Supplements)
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

            if (complaint is null || !complaint.ShouldAutoClose(now))
            {
                continue;
            }

            complaint.AutoClose(now);

            var label = (await _labels.BuildAsync([(complaint.TargetType, complaint.TargetId)], cancellationToken))
                [(complaint.TargetType, complaint.TargetId)];

            _notifier.Notify(
                complaint.ComplainantUserId,
                "KhieuNaiDaDong",
                "Khiếu nại đã đóng",
                $"Khiếu nại #{complaint.Id} ({label}) đã đóng vì quá 7 ngày kể từ lần Admin yêu cầu bổ sung mà bạn " +
                "chưa bổ sung thông tin.",
                nameof(Complaint),
                complaint.Id);

            if ((await SaveAsync(cancellationToken)).Succeeded)
            {
                closed++;
            }
        }

        return closed;
    }

    /// <summary>
    /// FR-157, database-design mục 12.1: người gọi có được khiếu nại đối tượng không, và người bị khiếu nại là ai.
    /// Đối tượng không tồn tại hoặc không thỏa điều kiện đều trả <c>Allowed = false</c> (404), không phân biệt.
    /// </summary>
    private async Task<TargetCheck> ResolveTargetAsync(
        long userId,
        bool asLandlord,
        ComplaintTargetType targetType,
        long targetId,
        CancellationToken cancellationToken)
    {
        switch (targetType)
        {
            case ComplaintTargetType.Room:
                return asLandlord
                    ? await ResolveOwnHiddenRoomAsync(userId, targetId, cancellationToken)
                    : await ResolveRoomForTenantAsync(userId, targetId, cancellationToken);

            case ComplaintTargetType.Contract:
                return ResolveParties(userId, await _db.Contracts
                    .Where(c => c.Id == targetId)
                    .Select(c => new Parties(c.TenantUserId, c.Room.Property.LandlordUserId))
                    .FirstOrDefaultAsync(cancellationToken));

            case ComplaintTargetType.Invoice:
                return ResolveParties(userId, await _db.Invoices
                    .Where(i => i.Id == targetId && i.Status != InvoiceStatus.Nhap)
                    .Select(i => new Parties(i.Contract.TenantUserId, i.Contract.Room.Property.LandlordUserId))
                    .FirstOrDefaultAsync(cancellationToken));

            case ComplaintTargetType.MaintenanceRequest:
                return ResolveParties(userId, await _db.MaintenanceRequests
                    .Where(m => m.Id == targetId)
                    .Select(m => new Parties(m.Contract.TenantUserId, m.Contract.Room.Property.LandlordUserId))
                    .FirstOrDefaultAsync(cancellationToken));

            case ComplaintTargetType.RoommateProfile:
                return asLandlord
                    ? TargetCheck.Denied
                    : await ResolveRoommateProfileAsync(userId, targetId, cancellationToken);

            default:
                return TargetCheck.Denied;
        }
    }

    /// <summary>
    /// Người thuê: phòng đang hiển thị công khai (BR-05), phòng của hợp đồng mình đứng tên, hoặc phòng mình từng gửi
    /// yêu cầu thuê, bất kể trạng thái yêu cầu — để báo tin sai cả khi tin đã gỡ hay yêu cầu bị từ chối.
    /// </summary>
    private async Task<TargetCheck> ResolveRoomForTenantAsync(long userId, long roomId, CancellationToken cancellationToken)
    {
        var rooms = _db.Rooms.Where(r => r.Id == roomId);

        var room = await rooms
            .Select(r => new
            {
                r.Property.LandlordUserId,
                HasDealt = _db.Contracts.Any(c => c.RoomId == r.Id && c.TenantUserId == userId)
                           || _db.RentalRequests.Any(q => q.RoomId == r.Id && q.TenantUserId == userId)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (room is null)
        {
            return TargetCheck.Denied;
        }

        var allowed = room.HasDealt || await rooms.WhereListed(_db.Users).AnyAsync(cancellationToken);

        return allowed ? TargetCheck.Allow(room.LandlordUserId) : TargetCheck.Denied;
    }

    /// <summary>
    /// Chủ trọ xin xem xét lại, không có người bị khiếu nại: phòng của mình đang DaAnBoiAdmin, hoặc phòng bất kỳ của
    /// mình khi đang bị cấm đăng tin (FR-167).
    /// </summary>
    private async Task<TargetCheck> ResolveOwnHiddenRoomAsync(long userId, long roomId, CancellationToken cancellationToken)
    {
        var allowed = await _db.Rooms.AnyAsync(
            r => r.Id == roomId
                 && r.Property.LandlordUserId == userId
                 && (r.VisibilityStatus == RoomVisibilityStatus.DaAnBoiAdmin
                     || _db.Users.Any(u => u.Id == userId && u.ListingSuspendedAt != null)),
            cancellationToken);

        return allowed ? TargetCheck.Allow(null) : TargetCheck.Denied;
    }

    /// <summary>
    /// Hồ sơ ở ghép của người khác, còn tồn tại, và một trong ba: người gọi xem được theo FR-114; hai bên từng có lời
    /// mời kết nối, bất kể trạng thái; người gọi đang chặn chủ hồ sơ. Hai điều kiện sau không xét việc bên nào đã chặn
    /// bên nào, để chặn trước không làm mất đường báo cáo (FR-118).
    /// </summary>
    private async Task<TargetCheck> ResolveRoommateProfileAsync(
        long userId,
        long profileId,
        CancellationToken cancellationToken)
    {
        var ownerUserId = await _db.RoommateProfiles
            .Where(p => p.Id == profileId)
            .Select(p => (long?)p.TenantUserId)
            .FirstOrDefaultAsync(cancellationToken);

        if (ownerUserId is null || ownerUserId == userId)
        {
            return TargetCheck.Denied;
        }

        var hasDealt = await _db.RoommateInvitations.AnyAsync(
                           i => (i.SenderUserId == userId && i.RecipientUserId == ownerUserId)
                                || (i.SenderUserId == ownerUserId && i.RecipientUserId == userId),
                           cancellationToken)
                       || await _db.RoommateBlocks.AnyAsync(
                           b => b.BlockerUserId == userId && b.BlockedUserId == ownerUserId,
                           cancellationToken);

        var allowed = hasDealt
                      || await _roommateConnections.FindViewableProfileAsync(userId, profileId, cancellationToken)
                          is not null;

        return allowed ? TargetCheck.Allow(ownerUserId) : TargetCheck.Denied;
    }

    /// <summary>Hợp đồng, hóa đơn, sự cố: người gọi là một bên của hợp đồng, người bị khiếu nại là bên còn lại.</summary>
    private static TargetCheck ResolveParties(long userId, Parties? parties)
    {
        if (parties is null)
        {
            return TargetCheck.Denied;
        }

        if (parties.TenantUserId == userId)
        {
            return TargetCheck.Allow(parties.LandlordUserId);
        }

        return parties.LandlordUserId == userId ? TargetCheck.Allow(parties.TenantUserId) : TargetCheck.Denied;
    }

    /// <summary>Hai người dùng cùng lúc thao tác trên một khiếu nại (xmin): bên lưu sau nhận 409.</summary>
    private async Task<ServiceResult> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail(
                StatusCodes.Status409Conflict,
                "Khiếu nại vừa được thay đổi bởi một thao tác khác. Hãy tải lại và thử lại.");
        }
    }

    /// <summary>
    /// FR-159, api-design mục 14: ảnh không trùng nhau, mỗi đường dẫn là file AnhKhieuNai đúng định dạng server sinh
    /// ra, nằm trong thư mục của chính người gửi và còn trên Storage. Số ảnh tối đa đã kiểm ở validator. Trả null khi
    /// hợp lệ.
    /// </summary>
    private async Task<string?> CheckImagePathsAsync(
        IReadOnlyList<string> paths,
        long userId,
        CancellationToken cancellationToken)
    {
        if (paths.Distinct(StringComparer.Ordinal).Count() != paths.Count)
        {
            return "Danh sách ảnh có ảnh bị trùng.";
        }

        var owned = await Task.WhenAll(
            paths.Select(path => _fileStorage.IsOwnedByAsync(path, FilePurpose.AnhKhieuNai, userId, cancellationToken)));

        return owned.All(isOwned => isOwned)
            ? null
            : "Đường dẫn ảnh không hợp lệ: chỉ nhận ảnh khiếu nại do chính bạn tải lên.";
    }

    private sealed record Parties(long TenantUserId, long LandlordUserId);

    private readonly record struct TargetCheck(bool Allowed, long? AccusedUserId)
    {
        public static TargetCheck Denied => new(false, null);

        public static TargetCheck Allow(long? accusedUserId) => new(true, accusedUserId);
    }
}
