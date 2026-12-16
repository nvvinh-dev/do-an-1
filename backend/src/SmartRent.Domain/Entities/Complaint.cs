using SmartRent.Domain.Enums;

namespace SmartRent.Domain.Entities;

/// <summary>
/// Khiếu nại do Người thuê hoặc Chủ trọ gửi, liên kết tới một bản ghi (BP-13, database-design mục 12.1).
/// <see cref="TargetId"/> không có khóa ngoại vì trỏ tới nhiều bảng.
/// </summary>
/// <remarks>
/// Các hàm đọc lần bổ sung đang chờ (<see cref="PendingSupplement"/>, <see cref="SupplementDeadline"/>,
/// <see cref="CanSupplement"/>, <see cref="CanViewTarget"/>, <see cref="ShouldAutoClose"/>) cần <see cref="Supplements"/> đã
/// được nạp.
/// </remarks>
public class Complaint
{
    public long Id { get; set; }

    public long ComplainantUserId { get; set; }

    public ComplaintTargetType TargetType { get; set; }

    public long TargetId { get; set; }

    /// <summary>
    /// Người bị khiếu nại, server suy ra từ đối tượng lúc gửi (FR-157) và không đổi về sau. Null khi Chủ trọ
    /// khiếu nại phòng của chính mình để xin xem xét lại việc ẩn tin hoặc lệnh cấm đăng tin.
    /// </summary>
    public long? AccusedUserId { get; set; }

    public ComplaintCategory Category { get; set; }

    /// <summary>1–2000 ký tự.</summary>
    public string Description { get; set; } = string.Empty;

    public ComplaintStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? AcceptedAt { get; set; }

    public long? AcceptedByUserId { get; set; }

    /// <summary>Kết luận khi DaXuLy, lý do khi BacBo; tối đa 500 ký tự. Bắt buộc ở hai trạng thái này.</summary>
    public string? ResolutionNote { get; set; }

    /// <summary>Các biện pháp khi DaXuLy, ít nhất một; null ở trạng thái khác.</summary>
    public List<ComplaintResolutionAction>? ResolutionActions { get; set; }

    /// <summary>Lúc sang DaXuLy hoặc BacBo.</summary>
    public DateTimeOffset? ResolvedAt { get; set; }

    public long? ResolvedByUserId { get; set; }

    /// <summary>Lúc hệ thống tự chuyển DaDong.</summary>
    public DateTimeOffset? ClosedAt { get; set; }

    /// <summary>Các lần Admin yêu cầu bổ sung, mỗi lần một dòng.</summary>
    public ICollection<ComplaintSupplement> Supplements { get; set; } = [];

    /// <summary>Ảnh gửi lúc tạo và ảnh gửi kèm các lần bổ sung.</summary>
    public ICollection<ComplaintImage> Images { get; set; } = [];

    /// <summary>Số ảnh tối đa mỗi lần gửi: lúc tạo, và mỗi lần bổ sung.</summary>
    public const int MaxImages = 5;

    /// <summary>Hạn bổ sung 7 ngày, tính đủ 168 giờ kể từ lần Admin yêu cầu gần nhất (kiến trúc mục 7.1).</summary>
    public static readonly TimeSpan SupplementWindow = TimeSpan.FromHours(168);

    /// <summary>ChoXuLy, DangXemXet, ChoBoSung — mỗi người tối đa một khiếu nại đang mở mỗi đối tượng (FR-158).</summary>
    public bool IsOpen => Status is ComplaintStatus.ChoXuLy or ComplaintStatus.DangXemXet or ComplaintStatus.ChoBoSung;

    /// <summary>
    /// Lần yêu cầu bổ sung chưa được trả lời. Khác null cả khi khiếu nại đã DaDong vì quá hạn (<see cref="AutoClose"/>
    /// giữ nguyên lần đó), nên muốn biết còn chờ bổ sung thì xét <see cref="Status"/> là ChoBoSung, không xét
    /// thuộc tính này.
    /// </summary>
    public ComplaintSupplement? PendingSupplement => Supplements.SingleOrDefault(s => s.IsPending);

    /// <summary>Hạn bổ sung; chỉ có khi khiếu nại đang ChoBoSung.</summary>
    public DateTimeOffset? SupplementDeadline
        => Status == ComplaintStatus.ChoBoSung ? PendingSupplement?.Deadline : null;

    public bool CanAccept => Status == ComplaintStatus.ChoXuLy;

    public bool CanRequestInfo => Status == ComplaintStatus.DangXemXet;

    public bool CanReject => Status == ComplaintStatus.DangXemXet;

    public bool CanResolve => Status == ComplaintStatus.DangXemXet;

    /// <summary>
    /// BR-24, FR-164: Admin chỉ đọc bản ghi liên kết khi khiếu nại đang được xem xét, hoặc chờ bổ sung còn trong hạn —
    /// quá 168 giờ thì không đọc được nữa, dù tác vụ định kỳ chưa kịp đóng.
    /// </summary>
    public bool CanViewTarget(DateTimeOffset now)
        => Status == ComplaintStatus.DangXemXet || CanSupplement(now);

    /// <summary>Quá 168 giờ kể từ lần yêu cầu thì không bổ sung được nữa, dù tác vụ định kỳ chưa kịp đóng.</summary>
    public bool CanSupplement(DateTimeOffset now)
        => Status == ComplaintStatus.ChoBoSung && now <= SupplementDeadline;

    /// <summary>Tác vụ định kỳ đóng khiếu nại ChoBoSung đã quá 168 giờ kể từ lần yêu cầu gần nhất.</summary>
    public bool ShouldAutoClose(DateTimeOffset now)
        => Status == ComplaintStatus.ChoBoSung && now > SupplementDeadline;

    /// <summary>ChoXuLy → DangXemXet.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanAccept"/> sai — lỗi lập trình.</exception>
    public void Accept(long adminUserId, DateTimeOffset now)
    {
        EnsureAllowed(CanAccept, nameof(Accept));

        Status = ComplaintStatus.DangXemXet;
        AcceptedAt = now;
        AcceptedByUserId = adminUserId;
    }

    /// <summary>DangXemXet → ChoBoSung, tạo một lần yêu cầu đang chờ; mốc 168 giờ tính từ lần này.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanRequestInfo"/> sai — lỗi lập trình.</exception>
    public ComplaintSupplement RequestInfo(string note, long adminUserId, DateTimeOffset now)
    {
        EnsureAllowed(CanRequestInfo, nameof(RequestInfo));

        var supplement = new ComplaintSupplement
        {
            Complaint = this,
            RequestNote = note,
            RequestedByUserId = adminUserId,
            RequestedAt = now
        };
        Supplements.Add(supplement);
        Status = ComplaintStatus.ChoBoSung;
        return supplement;
    }

    /// <summary>
    /// ChoBoSung → DangXemXet: ghi phần bổ sung vào lần đang chờ. Quyền sở hữu ảnh do service kiểm tra trước;
    /// thứ tự <paramref name="imagePaths"/> là thứ tự hiển thị.
    /// </summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanSupplement"/> sai — lỗi lập trình.</exception>
    public void Supplement(string responseText, IReadOnlyList<string> imagePaths, DateTimeOffset now)
    {
        EnsureAllowed(CanSupplement(now), nameof(Supplement));

        var pending = PendingSupplement!;
        pending.ResponseText = responseText;
        pending.RespondedAt = now;

        foreach (var image in NewImages(imagePaths))
        {
            image.ComplaintSupplement = pending;
            pending.Images.Add(image);
            Images.Add(image);
        }

        Status = ComplaintStatus.DangXemXet;
    }

    /// <summary>DangXemXet → BacBo, lý do lưu vào <see cref="ResolutionNote"/>.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanReject"/> sai — lỗi lập trình.</exception>
    public void Reject(string reason, long adminUserId, DateTimeOffset now)
    {
        EnsureAllowed(CanReject, nameof(Reject));

        Status = ComplaintStatus.BacBo;
        ResolutionNote = reason;
        ResolvedAt = now;
        ResolvedByUserId = adminUserId;
    }

    /// <summary>
    /// DangXemXet → DaXuLy, kèm kết luận và biện pháp. Biện pháp có đúng với khiếu nại hay không và việc thực hiện
    /// từng biện pháp do service lo trước.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="actions"/> rỗng hoặc trùng — validator phải chặn trước.</exception>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanResolve"/> sai — lỗi lập trình.</exception>
    public void Resolve(
        string note,
        IReadOnlyCollection<ComplaintResolutionAction> actions,
        long adminUserId,
        DateTimeOffset now)
    {
        if (actions.Count == 0 || actions.Distinct().Count() != actions.Count)
        {
            throw new ArgumentException("Biện pháp phải có ít nhất một phần tử và không trùng.", nameof(actions));
        }

        EnsureAllowed(CanResolve, nameof(Resolve));

        Status = ComplaintStatus.DaXuLy;
        ResolutionNote = note;
        ResolutionActions = [.. actions];
        ResolvedAt = now;
        ResolvedByUserId = adminUserId;
    }

    /// <summary>
    /// Biện pháp đầu tiên không áp dụng được cho khiếu nại này theo đối tượng và người bị khiếu nại (api-design mục 19);
    /// null khi mọi biện pháp đều đúng.
    /// </summary>
    /// <param name="accusedIsLandlord">Người bị khiếu nại đang có vai trò Chủ trọ.</param>
    public ComplaintResolutionAction? FirstInapplicableAction(
        IEnumerable<ComplaintResolutionAction> actions,
        bool accusedIsLandlord)
    {
        foreach (var action in actions)
        {
            var applicable = action switch
            {
                ComplaintResolutionAction.CanhCao or ComplaintResolutionAction.KhoaTaiKhoan
                    => AccusedUserId is not null,
                ComplaintResolutionAction.AnTin or ComplaintResolutionAction.GoAnTin
                    => TargetType == ComplaintTargetType.Room,
                ComplaintResolutionAction.AnMoiTin or ComplaintResolutionAction.ThuHoiVaiTroChuTro
                    => AccusedUserId is not null && accusedIsLandlord,
                // Chỉ Chủ trọ khiếu nại phòng của mình mới không có người bị khiếu nại (FR-157).
                ComplaintResolutionAction.GoAnMoiTin => AccusedUserId is null,
                _ => throw new ArgumentOutOfRangeException(nameof(actions), action, "Biện pháp chưa khai báo.")
            };

            if (!applicable)
            {
                return action;
            }
        }

        return null;
    }

    /// <summary>
    /// Ẩn tin, Gỡ ẩn tin và Gỡ ẩn mọi tin trái nhau hoặc trùng việc từng đôi một, chỉ chọn được một (api-design mục 19).
    /// </summary>
    public static bool HasConflictingActions(IReadOnlyCollection<ComplaintResolutionAction> actions)
        => actions.Count(a => a is ComplaintResolutionAction.AnTin
            or ComplaintResolutionAction.GoAnTin
            or ComplaintResolutionAction.GoAnMoiTin) > 1;

    /// <summary>
    /// Biện pháp đụng tới phòng của Chủ trọ: ẩn, gỡ ẩn tin, và thu hồi vai trò vì mọi phòng bị ẩn theo (FR-167, FR-168).
    /// </summary>
    public static bool TouchesRooms(IEnumerable<ComplaintResolutionAction> actions)
        => actions.Any(a => a is not (ComplaintResolutionAction.CanhCao or ComplaintResolutionAction.KhoaTaiKhoan));

    /// <summary>Biện pháp gỡ ẩn tin: chỉ áp dụng khi Chủ trọ của phòng còn vai trò Chủ trọ (FR-168).</summary>
    public static bool UnhidesRooms(IEnumerable<ComplaintResolutionAction> actions)
        => actions.Any(a => a is ComplaintResolutionAction.GoAnTin or ComplaintResolutionAction.GoAnMoiTin);

    /// <summary>ChoBoSung quá 168 giờ → DaDong; lần yêu cầu đang chờ giữ nguyên, không có phần bổ sung.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="ShouldAutoClose"/> sai — lỗi lập trình.</exception>
    public void AutoClose(DateTimeOffset now)
    {
        EnsureAllowed(ShouldAutoClose(now), nameof(AutoClose));

        Status = ComplaintStatus.DaDong;
        ClosedAt = now;
    }

    /// <summary>
    /// Service phải kiểm tra điều kiện bằng các hàm Can.../Should... và trả 409 (hoặc bỏ qua, với tác vụ định kỳ)
    /// trước khi đổi trạng thái; tới được đây mà điều kiện sai là lỗi lập trình, không phải lỗi nghiệp vụ.
    /// </summary>
    private void EnsureAllowed(bool allowed, string operation)
    {
        if (!allowed)
        {
            throw new InvalidOperationException($"Khiếu nại {Id} ở trạng thái {Status}: không thực hiện được {operation}.");
        }
    }

    private List<ComplaintImage> NewImages(IReadOnlyList<string> imagePaths)
        => imagePaths
            .Select((path, index) => new ComplaintImage { Complaint = this, Url = path, DisplayOrder = index })
            .ToList();

    /// <summary>
    /// FR-156: khiếu nại mới ở ChoXuLy. Quyền khiếu nại đối tượng, người bị khiếu nại, trùng khiếu nại đang mở và
    /// quyền sở hữu ảnh do service kiểm tra trước. Thứ tự <paramref name="imagePaths"/> là thứ tự hiển thị.
    /// </summary>
    public static Complaint Submit(
        long complainantUserId,
        ComplaintTargetType targetType,
        long targetId,
        long? accusedUserId,
        ComplaintCategory category,
        string description,
        IReadOnlyList<string> imagePaths,
        DateTimeOffset now)
    {
        var complaint = new Complaint
        {
            ComplainantUserId = complainantUserId,
            TargetType = targetType,
            TargetId = targetId,
            AccusedUserId = accusedUserId,
            Category = category,
            Description = description,
            Status = ComplaintStatus.ChoXuLy,
            CreatedAt = now
        };
        complaint.Images = complaint.NewImages(imagePaths);
        return complaint;
    }
}
