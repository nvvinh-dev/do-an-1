using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;

namespace SmartRent.UnitTests;

/// <summary>Vòng đời khiếu nại — BP-13, tài liệu phân tích mục 8.9, database-design mục 12.1.</summary>
public class ComplaintLifecycleTests
{
    /// <summary>Người thuê gửi lúc 9 giờ 07/12/2026 giờ Việt Nam.</summary>
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 7, 9, 0, 0, TimeSpan.FromHours(7));

    private const long TenantId = 21;
    private const long LandlordId = 8;
    private const long AdminId = 1;

    private static Complaint NewComplaint(IReadOnlyList<string>? imagePaths = null) => Complaint.Submit(
        TenantId,
        ComplaintTargetType.Invoice,
        88,
        LandlordId,
        ComplaintCategory.KhauTruThanhLy,
        "Chủ trọ trừ 2.000.000 đồng sơn lại tường.",
        imagePaths ?? [],
        CreatedAt);

    private static Complaint Reviewing()
    {
        var complaint = NewComplaint();
        complaint.Accept(AdminId, CreatedAt.AddHours(1));
        return complaint;
    }

    /// <summary>Admin yêu cầu bổ sung lúc 10 giờ 08/12/2026.</summary>
    private static readonly DateTimeOffset RequestedAt = CreatedAt.AddHours(25);

    private static Complaint WaitingForSupplement()
    {
        var complaint = Reviewing();
        complaint.RequestInfo("Gửi thêm ảnh tường lúc nhận phòng.", AdminId, RequestedAt);
        return complaint;
    }

    [Fact]
    public void Submit_ChoXuLy_GiuNguoiBiKhieuNaiVaThuTuAnh()
    {
        var complaint = NewComplaint(["a.jpg", "b.jpg"]);

        Assert.Equal(ComplaintStatus.ChoXuLy, complaint.Status);
        Assert.True(complaint.IsOpen);
        Assert.Equal(LandlordId, complaint.AccusedUserId);
        Assert.Equal(CreatedAt, complaint.CreatedAt);
        Assert.Equal(["a.jpg", "b.jpg"], complaint.Images.OrderBy(i => i.DisplayOrder).Select(i => i.Url));
        Assert.All(complaint.Images, i => Assert.Null(i.ComplaintSupplement));
        Assert.Null(complaint.SupplementDeadline);
    }

    [Fact]
    public void Accept_ChoXuLySangDangXemXet_GhiAdminTiepNhan()
    {
        var complaint = NewComplaint();
        var acceptedAt = CreatedAt.AddHours(1);

        complaint.Accept(AdminId, acceptedAt);

        Assert.Equal(ComplaintStatus.DangXemXet, complaint.Status);
        Assert.Equal(acceptedAt, complaint.AcceptedAt);
        Assert.Equal(AdminId, complaint.AcceptedByUserId);
        Assert.True(complaint.CanViewTarget(acceptedAt));
    }

    [Fact]
    public void RequestInfo_DangXemXetSangChoBoSung_HanLa168GioSauLanYeuCau()
    {
        var complaint = WaitingForSupplement();

        Assert.Equal(ComplaintStatus.ChoBoSung, complaint.Status);
        Assert.True(complaint.IsOpen);
        Assert.True(complaint.CanViewTarget(RequestedAt));
        var pending = Assert.Single(complaint.Supplements);
        Assert.Same(pending, complaint.PendingSupplement);
        Assert.Equal(AdminId, pending.RequestedByUserId);
        // 10 giờ 08/12 + 168 giờ = 10 giờ 15/12/2026
        Assert.Equal(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(7)), complaint.SupplementDeadline);
    }

    [Fact]
    public void Supplement_DungHan_VeDangXemXetVaGanAnhVaoLanBoSung()
    {
        var complaint = WaitingForSupplement();
        var respondedAt = RequestedAt.AddHours(168);

        Assert.True(complaint.CanSupplement(respondedAt));
        complaint.Supplement("Ảnh tường lúc nhận phòng.", ["c.jpg"], respondedAt);

        Assert.Equal(ComplaintStatus.DangXemXet, complaint.Status);
        var supplement = Assert.Single(complaint.Supplements);
        Assert.Equal("Ảnh tường lúc nhận phòng.", supplement.ResponseText);
        Assert.Equal(respondedAt, supplement.RespondedAt);
        Assert.Null(complaint.PendingSupplement);
        Assert.Null(complaint.SupplementDeadline);
        var image = Assert.Single(complaint.Images);
        Assert.Same(supplement, image.ComplaintSupplement);
        Assert.Equal(0, image.DisplayOrder);
        Assert.Same(image, Assert.Single(supplement.Images));
    }

    [Fact]
    public void Supplement_QuaMotGiay168Gio_KhongBoSungDuocMaTuDong()
    {
        var complaint = WaitingForSupplement();
        var now = RequestedAt.AddHours(168).AddSeconds(1);

        Assert.False(complaint.CanSupplement(now));
        Assert.True(complaint.ShouldAutoClose(now));
        Assert.Throws<InvalidOperationException>(() => complaint.Supplement("Muộn.", [], now));
        Assert.Equal(ComplaintStatus.ChoBoSung, complaint.Status);
    }

    [Fact]
    public void CanViewTarget_ChoBoSungQua168Gio_KhongDocDuocDuChuaDong()
    {
        var complaint = WaitingForSupplement();
        var deadline = RequestedAt.AddHours(168);

        Assert.True(complaint.CanViewTarget(deadline));
        Assert.False(complaint.CanViewTarget(deadline.AddSeconds(1)));
        Assert.Equal(ComplaintStatus.ChoBoSung, complaint.Status);
    }

    [Fact]
    public void AutoClose_QuaHan_DaDongVaGiuLanYeuCauChuaTraLoi()
    {
        var complaint = WaitingForSupplement();
        var now = RequestedAt.AddHours(169);

        complaint.AutoClose(now);

        Assert.Equal(ComplaintStatus.DaDong, complaint.Status);
        Assert.Equal(now, complaint.ClosedAt);
        Assert.False(complaint.IsOpen);
        Assert.False(complaint.CanViewTarget(now));
        Assert.Null(Assert.Single(complaint.Supplements).RespondedAt);
    }

    [Fact]
    public void AutoClose_ChuaQuaHan_KhongDong()
    {
        var complaint = WaitingForSupplement();
        var now = RequestedAt.AddHours(168);

        Assert.False(complaint.ShouldAutoClose(now));
        Assert.Throws<InvalidOperationException>(() => complaint.AutoClose(now));
    }

    [Fact]
    public void RequestInfo_LanThuHai_HanTinhLaiTuLanYeuCauGanNhat()
    {
        var complaint = WaitingForSupplement();
        complaint.Supplement("Lần một.", [], RequestedAt.AddHours(2));
        var secondRequest = RequestedAt.AddHours(100);

        complaint.RequestInfo("Gửi thêm biên bản bàn giao.", AdminId, secondRequest);

        Assert.Equal(2, complaint.Supplements.Count);
        Assert.Equal(secondRequest, complaint.PendingSupplement!.RequestedAt);
        Assert.Equal(secondRequest.AddHours(168), complaint.SupplementDeadline);
        // Đã quá 168 giờ tính từ lần đầu nhưng vẫn trong hạn của lần thứ hai.
        Assert.True(complaint.CanSupplement(RequestedAt.AddHours(200)));
        Assert.False(complaint.ShouldAutoClose(RequestedAt.AddHours(200)));
    }

    [Fact]
    public void Reject_DangXemXetSangBacBo_LyDoLuuVaoResolutionNote()
    {
        var complaint = Reviewing();
        var now = CreatedAt.AddHours(5);

        complaint.Reject("Khoản trừ có biên bản hai bên ký.", AdminId, now);

        Assert.Equal(ComplaintStatus.BacBo, complaint.Status);
        Assert.Equal("Khoản trừ có biên bản hai bên ký.", complaint.ResolutionNote);
        Assert.Null(complaint.ResolutionActions);
        Assert.Equal(now, complaint.ResolvedAt);
        Assert.Equal(AdminId, complaint.ResolvedByUserId);
        Assert.False(complaint.IsOpen);
    }

    [Fact]
    public void Resolve_DangXemXetSangDaXuLy_GhiKetLuanVaBienPhap()
    {
        var complaint = Reviewing();
        var now = CreatedAt.AddHours(5);

        complaint.Resolve("Trừ cọc không có căn cứ.", [ComplaintResolutionAction.CanhCao], AdminId, now);

        Assert.Equal(ComplaintStatus.DaXuLy, complaint.Status);
        Assert.Equal("Trừ cọc không có căn cứ.", complaint.ResolutionNote);
        Assert.Equal([ComplaintResolutionAction.CanhCao], complaint.ResolutionActions);
        Assert.Equal(now, complaint.ResolvedAt);
        Assert.Equal(AdminId, complaint.ResolvedByUserId);
    }

    [Fact]
    public void Resolve_BienPhapRongHoacTrung_BaoLoiVaKhongDoiTrangThai()
    {
        var complaint = Reviewing();

        Assert.Throws<ArgumentException>(() => complaint.Resolve("Kết luận.", [], AdminId, CreatedAt));
        Assert.Throws<ArgumentException>(() => complaint.Resolve(
            "Kết luận.", [ComplaintResolutionAction.AnTin, ComplaintResolutionAction.AnTin], AdminId, CreatedAt));
        Assert.Equal(ComplaintStatus.DangXemXet, complaint.Status);
    }

    /// <summary>Biện pháp nào áp dụng được cho khiếu nại nào — bảng biện pháp ở api-design mục 19.</summary>
    [Theory]
    [InlineData(ComplaintResolutionAction.CanhCao, ComplaintTargetType.Invoice, true, false, true)]
    [InlineData(ComplaintResolutionAction.CanhCao, ComplaintTargetType.Room, false, false, false)]
    [InlineData(ComplaintResolutionAction.KhoaTaiKhoan, ComplaintTargetType.RoommateProfile, true, false, true)]
    [InlineData(ComplaintResolutionAction.KhoaTaiKhoan, ComplaintTargetType.Room, false, false, false)]
    [InlineData(ComplaintResolutionAction.AnTin, ComplaintTargetType.Room, true, true, true)]
    [InlineData(ComplaintResolutionAction.AnTin, ComplaintTargetType.Contract, true, true, false)]
    [InlineData(ComplaintResolutionAction.GoAnTin, ComplaintTargetType.Room, false, false, true)]
    [InlineData(ComplaintResolutionAction.GoAnTin, ComplaintTargetType.MaintenanceRequest, true, true, false)]
    [InlineData(ComplaintResolutionAction.AnMoiTin, ComplaintTargetType.Contract, true, true, true)]
    [InlineData(ComplaintResolutionAction.AnMoiTin, ComplaintTargetType.Contract, true, false, false)]
    [InlineData(ComplaintResolutionAction.AnMoiTin, ComplaintTargetType.Room, false, false, false)]
    [InlineData(ComplaintResolutionAction.GoAnMoiTin, ComplaintTargetType.Room, false, false, true)]
    [InlineData(ComplaintResolutionAction.GoAnMoiTin, ComplaintTargetType.Room, true, true, false)]
    [InlineData(ComplaintResolutionAction.ThuHoiVaiTroChuTro, ComplaintTargetType.Invoice, true, true, true)]
    [InlineData(ComplaintResolutionAction.ThuHoiVaiTroChuTro, ComplaintTargetType.Invoice, true, false, false)]
    public void FirstInapplicableAction_TheoDoiTuongVaNguoiBiKhieuNai(
        ComplaintResolutionAction action,
        ComplaintTargetType targetType,
        bool hasAccused,
        bool accusedIsLandlord,
        bool applicable)
    {
        var complaint = NewComplaint();
        complaint.TargetType = targetType;
        complaint.AccusedUserId = hasAccused ? LandlordId : null;

        Assert.Equal(applicable ? null : action, complaint.FirstInapplicableAction([action], accusedIsLandlord));
    }

    [Fact]
    public void FirstInapplicableAction_MotBienPhapSaiTrongNhieu_TraBienPhapSai()
    {
        // Khiếu nại hóa đơn: cảnh cáo được, ẩn tin thì không vì không phải phòng.
        Assert.Equal(
            ComplaintResolutionAction.AnTin,
            NewComplaint().FirstInapplicableAction(
                [ComplaintResolutionAction.CanhCao, ComplaintResolutionAction.AnTin], accusedIsLandlord: true));
    }

    [Theory]
    [InlineData(ComplaintResolutionAction.AnTin, ComplaintResolutionAction.GoAnTin, true)]
    [InlineData(ComplaintResolutionAction.GoAnMoiTin, ComplaintResolutionAction.GoAnTin, true)]
    [InlineData(ComplaintResolutionAction.AnTin, ComplaintResolutionAction.GoAnMoiTin, true)]
    [InlineData(ComplaintResolutionAction.CanhCao, ComplaintResolutionAction.GoAnTin, false)]
    [InlineData(ComplaintResolutionAction.CanhCao, ComplaintResolutionAction.KhoaTaiKhoan, false)]
    public void HasConflictingActions_CapTraiNhau(
        ComplaintResolutionAction first,
        ComplaintResolutionAction second,
        bool conflicting)
    {
        Assert.Equal(conflicting, Complaint.HasConflictingActions([first, second]));
        Assert.Equal(conflicting, Complaint.HasConflictingActions([second, first]));
    }

    [Theory]
    [InlineData(ComplaintResolutionAction.CanhCao, false)]
    [InlineData(ComplaintResolutionAction.KhoaTaiKhoan, false)]
    [InlineData(ComplaintResolutionAction.AnTin, true)]
    [InlineData(ComplaintResolutionAction.GoAnTin, true)]
    [InlineData(ComplaintResolutionAction.AnMoiTin, true)]
    [InlineData(ComplaintResolutionAction.GoAnMoiTin, true)]
    [InlineData(ComplaintResolutionAction.ThuHoiVaiTroChuTro, true)]
    public void TouchesRooms_TheoTungBienPhap(ComplaintResolutionAction action, bool touches)
        => Assert.Equal(touches, Complaint.TouchesRooms([action]));

    /// <summary>FR-168: Chủ trọ đã bị thu hồi vai trò thì không gỡ ẩn tin được, các biện pháp khác không xét điều này.</summary>
    [Theory]
    [InlineData(ComplaintResolutionAction.CanhCao, false)]
    [InlineData(ComplaintResolutionAction.KhoaTaiKhoan, false)]
    [InlineData(ComplaintResolutionAction.AnTin, false)]
    [InlineData(ComplaintResolutionAction.GoAnTin, true)]
    [InlineData(ComplaintResolutionAction.AnMoiTin, false)]
    [InlineData(ComplaintResolutionAction.GoAnMoiTin, true)]
    [InlineData(ComplaintResolutionAction.ThuHoiVaiTroChuTro, false)]
    public void UnhidesRooms_TheoTungBienPhap(ComplaintResolutionAction action, bool unhides)
        => Assert.Equal(unhides, Complaint.UnhidesRooms([ComplaintResolutionAction.CanhCao, action]));

    public static TheoryData<ComplaintStatus> AllStatuses => new(Enum.GetValues<ComplaintStatus>());

    /// <summary>Mỗi thao tác chỉ chạy đúng trạng thái nguồn ở database-design mục 12.1; ngoài ra là 409.</summary>
    [Theory]
    [MemberData(nameof(AllStatuses))]
    public void ChuyenTiepNgoaiVongDoi_BiTuChoi(ComplaintStatus status)
    {
        var complaint = InStatus(status);
        var now = RequestedAt.AddHours(1);

        Assert.Equal(status == ComplaintStatus.ChoXuLy, complaint.CanAccept);
        Assert.Equal(status == ComplaintStatus.DangXemXet, complaint.CanRequestInfo);
        Assert.Equal(status == ComplaintStatus.DangXemXet, complaint.CanReject);
        Assert.Equal(status == ComplaintStatus.DangXemXet, complaint.CanResolve);
        Assert.Equal(status == ComplaintStatus.ChoBoSung, complaint.CanSupplement(now));
        Assert.Equal(status is ComplaintStatus.DangXemXet or ComplaintStatus.ChoBoSung, complaint.CanViewTarget(now));
        Assert.Equal(
            status is ComplaintStatus.ChoXuLy or ComplaintStatus.DangXemXet or ComplaintStatus.ChoBoSung,
            complaint.IsOpen);

        if (!complaint.CanAccept)
        {
            Assert.Throws<InvalidOperationException>(() => InStatus(status).Accept(AdminId, now));
        }

        if (!complaint.CanRequestInfo)
        {
            Assert.Throws<InvalidOperationException>(() => InStatus(status).RequestInfo("Ghi chú.", AdminId, now));
        }

        if (!complaint.CanReject)
        {
            Assert.Throws<InvalidOperationException>(() => InStatus(status).Reject("Lý do.", AdminId, now));
        }

        if (!complaint.CanResolve)
        {
            Assert.Throws<InvalidOperationException>(() => InStatus(status).Resolve(
                "Kết luận.", [ComplaintResolutionAction.CanhCao], AdminId, now));
        }

        if (!complaint.CanSupplement(now))
        {
            Assert.Throws<InvalidOperationException>(() => InStatus(status).Supplement("Bổ sung.", [], now));
        }

        Assert.Throws<InvalidOperationException>(() => InStatus(status).AutoClose(now));
    }

    /// <summary>Đưa khiếu nại tới trạng thái cần thử bằng đúng các bước của vòng đời.</summary>
    private static Complaint InStatus(ComplaintStatus status)
    {
        switch (status)
        {
            case ComplaintStatus.ChoXuLy:
                return NewComplaint();
            case ComplaintStatus.DangXemXet:
                return Reviewing();
            case ComplaintStatus.ChoBoSung:
                return WaitingForSupplement();
            case ComplaintStatus.DaXuLy:
                var resolved = Reviewing();
                resolved.Resolve("Kết luận.", [ComplaintResolutionAction.CanhCao], AdminId, CreatedAt.AddHours(2));
                return resolved;
            case ComplaintStatus.BacBo:
                var rejected = Reviewing();
                rejected.Reject("Lý do.", AdminId, CreatedAt.AddHours(2));
                return rejected;
            case ComplaintStatus.DaDong:
                var closed = WaitingForSupplement();
                closed.AutoClose(RequestedAt.AddHours(169));
                return closed;
            default:
                throw new ArgumentOutOfRangeException(nameof(status));
        }
    }
}
