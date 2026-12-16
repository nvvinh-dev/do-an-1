using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartRent.Api.Contracts;
using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;
using SmartRent.Infrastructure.Identity;
using SmartRent.Infrastructure.Persistence;

namespace SmartRent.Api.Services;

/// <summary>Quản lý tài khoản người dùng — FR-09; thu hồi vai trò Chủ trọ khi xử lý khiếu nại — FR-168.</summary>
public class UserAdminService
{
    private const string LandlordRevokedReason = "Chủ trọ không còn cho thuê phòng trên hệ thống.";

    private readonly AppDbContext _db;
    private readonly AuditLogger _auditLogger;
    private readonly Notifier _notifier;

    public UserAdminService(
        AppDbContext db,
        AuditLogger auditLogger,
        Notifier notifier)
    {
        _db = db;
        _auditLogger = auditLogger;
        _notifier = notifier;
    }

    public async Task<PagedResponse<UserListItemResponse>> ListAsync(
        string? role,
        bool? isLocked,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Users.AsNoTracking();

        if (isLocked is not null)
        {
            query = query.Where(u => u.IsLocked == isLocked);
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var userIds = from userRole in _db.UserRoles
                          join appRole in _db.Roles on userRole.RoleId equals appRole.Id
                          where appRole.Name == role
                          select userRole.UserId;

            query = query.Where(u => userIds.Contains(u.Id));
        }

        var total = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderBy(u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Vai trò của cả trang lấy bằng một truy vấn, không gọi riêng cho từng tài khoản.
        var pageUserIds = users.Select(u => u.Id).ToList();

        var rolesByUser = (await (from userRole in _db.UserRoles
                                  join appRole in _db.Roles on userRole.RoleId equals appRole.Id
                                  where pageUserIds.Contains(userRole.UserId)
                                  select new { userRole.UserId, appRole.Name })
                                 .ToListAsync(cancellationToken))
            .ToLookup(r => r.UserId, r => r.Name!);

        // Số hợp đồng chưa kết thúc để giao diện cảnh báo trước khi khóa Chủ trọ (FR-09).
        var activeContractCounts = await _db.Contracts
            .AsNoTracking()
            .Where(c => pageUserIds.Contains(c.Room.Property.LandlordUserId)
                        && c.Status != ContractStatus.DaThanhLy
                        && c.Status != ContractStatus.DaHuy)
            .GroupBy(c => c.Room.Property.LandlordUserId)
            .Select(group => new { LandlordUserId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.LandlordUserId, group => group.Count, cancellationToken);

        var items = users
            .Select(user => new UserListItemResponse(
                user.Id,
                user.Email!,
                user.FullName,
                user.PhoneNumber,
                user.IsLocked,
                user.LockReason,
                user.RegisteredAt,
                [.. rolesByUser[user.Id]],
                rolesByUser[user.Id].Contains(AppRoles.Landlord)
                    ? activeContractCounts.GetValueOrDefault(user.Id)
                    : null))
            .ToList();

        return new PagedResponse<UserListItemResponse>(
            items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    /// <summary>
    /// FR-168: Chủ trọ còn hợp đồng chưa kết thúc, hóa đơn chưa thu hoặc khoản cọc cần hoàn (hợp đồng hủy sau khi đã
    /// nhận cọc, hóa đơn thanh lý chờ hoàn cọc) — còn một trong các khoản này thì không thu hồi được vai trò Chủ trọ.
    /// </summary>
    public async Task<bool> HasOpenLandlordObligationsAsync(
        long landlordUserId,
        CancellationToken cancellationToken = default)
        => await _db.Contracts.AnyAsync(
               c => c.Room.Property.LandlordUserId == landlordUserId
                    && ((c.Status != ContractStatus.DaThanhLy && c.Status != ContractStatus.DaHuy)
                        || (c.Status == ContractStatus.DaHuy
                            && c.DepositReceivedAt != null
                            && c.DepositRefundedAt == null)),
               cancellationToken)
           || await _db.Invoices.AnyAsync(
               i => i.Contract.Room.Property.LandlordUserId == landlordUserId
                    && (Invoice.OutstandingStatuses.Contains(i.Status)
                        || i.Status == InvoiceStatus.ChoHoanCoc),
               cancellationToken);

    public async Task<ServiceResult> LockAsync(
        long adminUserId,
        long targetUserId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var result = await ApplyLockAsync(adminUserId, targetUserId, reason, complaintId: null, cancellationToken);

        if (result.Succeeded)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    /// <summary>
    /// Khóa tài khoản kèm nhật ký và thông báo nhưng không lưu — cho xử lý khiếu nại (BP-13), để bên gọi lưu cùng các
    /// thay đổi khác. <paramref name="complaintId"/> có giá trị thì được ghi vào nhật ký (FR-170).
    /// </summary>
    public async Task<ServiceResult> ApplyLockAsync(
        long adminUserId,
        long targetUserId,
        string reason,
        long? complaintId,
        CancellationToken cancellationToken = default)
    {
        // Tự khóa chính mình sẽ làm mất quyền quản trị và không có đường khôi phục
        // trong hệ thống, nên chặn từ đầu.
        if (adminUserId == targetUserId)
        {
            return ServiceResult.Fail(
                StatusCodes.Status422UnprocessableEntity, "Không thể tự khóa tài khoản của chính mình.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);

        if (user is null)
        {
            return ServiceResult.Fail(StatusCodes.Status404NotFound, "Không tìm thấy tài khoản.");
        }

        if (user.IsLocked)
        {
            return ServiceResult.Fail(StatusCodes.Status409Conflict, "Tài khoản đã bị khóa.");
        }

        var trimmedReason = reason.Trim();
        user.IsLocked = true;
        user.LockReason = trimmedReason;

        _auditLogger.Write(
            adminUserId,
            "KhoaTaiKhoan",
            nameof(AppUser),
            user.Id,
            new { IsLocked = false },
            complaintId is { } id
                ? new { IsLocked = true, Reason = trimmedReason, ComplaintId = id }
                : new { IsLocked = true, Reason = trimmedReason });

        _notifier.Notify(
            user.Id,
            "TaiKhoanBiKhoa",
            "Tài khoản của bạn đã bị khóa",
            $"Lý do: {trimmedReason}.",
            nameof(AppUser),
            user.Id);

        return ServiceResult.Ok();
    }

    /// <summary>
    /// FR-168: thu hồi vai trò Chủ trọ khi xử lý khiếu nại. Chỉ sửa DbContext, không lưu — bên gọi lưu cùng các thay đổi
    /// khác. Phải gọi trong transaction đã mở: khóa mọi phòng của Chủ trọ để không có phòng nào vừa được bật hiển thị hay
    /// yêu cầu thuê nào vừa được gửi, được duyệt lọt qua.
    /// </summary>
    public async Task<ServiceResult> ApplyLandlordRevocationAsync(
        long adminUserId,
        long landlordUserId,
        long complaintId,
        CancellationToken cancellationToken = default)
    {
        await _db.LockPropertiesAndRoomsOfLandlordAsync(landlordUserId, cancellationToken);

        // Đọc vai trò sau khi giữ khóa: hai khiếu nại cùng thu hồi một Chủ trọ thì lần sau chờ lần trước xong rồi dừng ở
        // đây. Chủ trọ chưa có khu trọ nào thì không có dòng để khóa, lần sau bị chặn khi xóa dòng user_roles đã mất.
        var landlordRole = await (from userRole in _db.UserRoles
                                  join role in _db.Roles on userRole.RoleId equals role.Id
                                  where userRole.UserId == landlordUserId && role.Name == AppRoles.Landlord
                                  select userRole)
            .FirstOrDefaultAsync(cancellationToken);

        if (landlordRole is null)
        {
            return ServiceResult.Fail(StatusCodes.Status409Conflict, "Tài khoản này không còn là Chủ trọ.");
        }

        if (await HasOpenLandlordObligationsAsync(landlordUserId, cancellationToken))
        {
            return ServiceResult.Fail(
                StatusCodes.Status409Conflict,
                "Chủ trọ còn hợp đồng chưa kết thúc, hóa đơn chưa thu hoặc khoản cọc cần hoàn nên chưa thu hồi được " +
                "vai trò. Hãy dùng biện pháp Ẩn mọi tin để chặn khách mới.");
        }

        var user = await _db.Users.FirstAsync(u => u.Id == landlordUserId, cancellationToken);
        var now = DateTimeOffset.UtcNow;

        await ReplaceLandlordRoleWithTenantAsync(landlordRole, cancellationToken);

        // Token cũ còn mang vai trò Chủ trọ tối đa 60 phút: lệnh cấm chặn bật hiển thị phòng trong khoảng này.
        user.ListingSuspendedAt ??= now;

        _auditLogger.Write(
            adminUserId,
            "ThuHoiVaiTroChuTro",
            nameof(AppUser),
            landlordUserId,
            new { Role = AppRoles.Landlord },
            new { Role = AppRoles.Tenant, user.ListingSuspendedAt, ComplaintId = complaintId });

        var applications = await _db.LandlordApplications
            .Where(a => a.UserId == landlordUserId && a.Status == LandlordApplicationStatus.DaDuyet)
            .ToListAsync(cancellationToken);

        foreach (var application in applications)
        {
            application.Revoke();
        }

        var rooms = await _db.Rooms
            .Include(r => r.Property)
            .Where(r => r.Property.LandlordUserId == landlordUserId
                        && r.OccupancyStatus != RoomOccupancyStatus.LuuTru)
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken);

        // Lọc trên entity, không lọc trong truy vấn: biện pháp khác của cùng lần xử lý có thể đã ẩn phòng mà chưa lưu.
        foreach (var room in rooms.Where(r => r.CanBeHiddenByAdmin))
        {
            var previous = room.VisibilityStatus;
            room.HideByAdmin();

            _auditLogger.Write(
                adminUserId,
                "AnTinDang",
                nameof(Room),
                room.Id,
                new { VisibilityStatus = previous.ToString() },
                new { VisibilityStatus = room.VisibilityStatus.ToString(), ComplaintId = complaintId });
        }

        await RejectOpenRentalRequestsAsync(rooms, now, cancellationToken);

        return ServiceResult.Ok();
    }

    /// <summary>
    /// Mỗi tài khoản có đúng một vai trò. Sửa thẳng bảng user_roles thay vì qua UserManager, vì UserManager tự lưu từng
    /// thao tác.
    /// </summary>
    private async Task ReplaceLandlordRoleWithTenantAsync(
        IdentityUserRole<long> landlordRole,
        CancellationToken cancellationToken)
    {
        var tenantRoleId = await _db.Roles
            .Where(r => r.Name == AppRoles.Tenant)
            .Select(r => r.Id)
            .SingleAsync(cancellationToken);

        _db.UserRoles.Remove(landlordRole);
        _db.UserRoles.Add(new IdentityUserRole<long> { UserId = landlordRole.UserId, RoleId = tenantRoleId });
    }

    /// <summary>Yêu cầu Chờ duyệt, Đã duyệt của các phòng chuyển Từ chối; phòng giữ chỗ cho yêu cầu Đã duyệt về Trống.</summary>
    private async Task RejectOpenRentalRequestsAsync(
        IReadOnlyCollection<Room> rooms,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var roomsById = rooms.ToDictionary(r => r.Id);
        var roomIds = roomsById.Keys.ToList();

        var requests = await _db.RentalRequests
            .Where(r => roomIds.Contains(r.RoomId)
                        && (r.Status == RentalRequestStatus.ChoDuyet || r.Status == RentalRequestStatus.DaDuyet))
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken);

        // Lọc lại trên entity như với phòng: ẩn tin trong cùng lần xử lý đã từ chối yêu cầu mà chưa lưu.
        foreach (var request in requests.Where(
                     r => r.Status is RentalRequestStatus.ChoDuyet or RentalRequestStatus.DaDuyet))
        {
            var room = roomsById[request.RoomId];

            if (request.RejectOnLandlordRevoked(LandlordRevokedReason, now)
                && room.OccupancyStatus == RoomOccupancyStatus.DangGiuCho)
            {
                room.OccupancyStatus = RoomOccupancyStatus.Trong;
            }

            _notifier.Notify(
                request.TenantUserId,
                "YeuCauThueBiTuChoi",
                "Yêu cầu thuê bị từ chối",
                $"Yêu cầu thuê phòng {room.Code} ({room.Property.Name}) bị từ chối. Lý do: {LandlordRevokedReason}",
                nameof(RentalRequest),
                request.Id);
        }
    }

    public async Task<ServiceResult> UnlockAsync(
        long adminUserId,
        long targetUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);

        if (user is null)
        {
            return ServiceResult.Fail(StatusCodes.Status404NotFound, "Không tìm thấy tài khoản.");
        }

        if (!user.IsLocked)
        {
            return ServiceResult.Fail(StatusCodes.Status409Conflict, "Tài khoản đang không bị khóa.");
        }

        var previousReason = user.LockReason;
        user.IsLocked = false;
        user.LockReason = null;

        _auditLogger.Write(
            adminUserId,
            "MoKhoaTaiKhoan",
            nameof(AppUser),
            user.Id,
            new { IsLocked = true, Reason = previousReason },
            new { IsLocked = false });

        _notifier.Notify(
            user.Id,
            "TaiKhoanDuocMoKhoa",
            "Tài khoản của bạn đã được mở khóa",
            "Bạn có thể đăng nhập và sử dụng hệ thống bình thường.",
            nameof(AppUser),
            user.Id);

        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult.Ok();
    }
}
