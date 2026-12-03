using System.Text.RegularExpressions;
using SmartRent.Domain;
using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;

namespace SmartRent.UnitTests;

/// <summary>
/// Cổng thanh toán giả lập — BR-29, FR-149 tới FR-153, api-design mục 9.2, database-design mục 6.4. Giao dịch hóa đơn
/// 2.350.000 tạo lúc 10 giờ 10 sáng 01/12/2026 giờ Việt Nam (03:10 UTC), hết hạn 10 giờ 25.
/// </summary>
public class PaymentGatewayTests
{
    private const string Secret = "khoa-thu-nghiem-cua-unit-test-dai-hon-32-ky-tu";

    private const long TenantUserId = 31;

    private static DateTimeOffset Vn(int year, int month, int day, int hour, int minute = 0, int second = 0)
        => new(year, month, day, hour, minute, second, TimeSpan.FromHours(7));

    private static readonly DateTimeOffset CreatedAt = Vn(2026, 12, 1, 10, 10);

    private static PaymentTransaction Pending(decimal amount = 2_350_000)
    {
        var transaction = PaymentTransaction.Create(
            PaymentTransactionPurpose.HoaDon, 128, TenantUserId, amount, CreatedAt);
        transaction.Id = 501;
        return transaction;
    }

    private static PaymentGatewayMessage Message(
        decimal amount = 2_350_000,
        string result = "ThanhCong",
        string signature = "")
        => new("SR261201A7K2Q9", "MG-00018342", amount, result, "2026-12-01T03:15:22Z", signature);

    /// <summary>Hóa đơn kỳ 01/11 – 30/11/2026, tổng 2.350.000, phát hành 26/11, hạn 01/12.</summary>
    private static Invoice Issued()
    {
        var invoice = new Invoice
        {
            Id = 128,
            ContractId = 4,
            Type = InvoiceType.DinhKy,
            PeriodStart = new DateOnly(2026, 11, 1),
            PeriodEnd = new DateOnly(2026, 11, 30),
            TotalAmount = 2_350_000,
            Status = InvoiceStatus.Nhap
        };

        invoice.Issue(Vn(2026, 11, 26, 9), 5);

        return invoice;
    }

    // ---------------------------------------------------------------- Tạo giao dịch

    [Fact]
    public void Create_GiaoDichHoaDon_ChoThanhToanHan15Phut()
    {
        var transaction = Pending();

        Assert.Equal(PaymentTransactionStatus.ChoThanhToan, transaction.Status);
        Assert.Equal(128, transaction.InvoiceId);
        Assert.Null(transaction.ContractId);
        Assert.Equal(TenantUserId, transaction.PayerUserId);
        Assert.Equal(2_350_000, transaction.Amount);
        Assert.Equal(Vn(2026, 12, 1, 10, 25), transaction.ExpiresAt);
        Assert.Null(transaction.CompletedAt);
    }

    [Fact]
    public void Create_GiaoDichTienCoc_ChiCoHopDong()
    {
        var transaction = PaymentTransaction.Create(PaymentTransactionPurpose.TienCoc, 36, TenantUserId, 3_000_000, CreatedAt);

        Assert.Equal(36, transaction.ContractId);
        Assert.Null(transaction.InvoiceId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_SoTienKhongDuong_NemLoi(decimal amount)
        => Assert.Throws<ArgumentException>(
            () => PaymentTransaction.Create(PaymentTransactionPurpose.HoaDon, 128, TenantUserId, amount, CreatedAt));

    /// <summary>Mã theo ngày giờ Việt Nam: 01/12 lúc 6 giờ sáng giờ Việt Nam vẫn là 30/11 theo UTC.</summary>
    [Fact]
    public void GenerateCode_SRNgayVietNamVaSauKyTuNgauNhien()
    {
        var code = PaymentTransaction.GenerateCode(Vn(2026, 12, 1, 6));

        Assert.Matches(new Regex("^SR261201[A-Z0-9]{6}$"), code);
    }

    [Fact]
    public void GenerateCode_HaiLanGoiKhacNhau()
    {
        var codes = Enumerable.Range(0, 50).Select(_ => PaymentTransaction.GenerateCode(CreatedAt)).ToHashSet();

        Assert.True(codes.Count > 45);
    }

    // ---------------------------------------------------------------- Hết hạn và hủy khi tạo giao dịch mới

    [Fact]
    public void IsExpired_DungLucHetHanChuaQua_SauDoMotGiayLaQua()
    {
        var transaction = Pending();

        Assert.False(transaction.IsExpired(Vn(2026, 12, 1, 10, 25)));
        Assert.True(transaction.IsExpired(Vn(2026, 12, 1, 10, 25, 1)));
    }

    [Fact]
    public void ExpireIfDue_ChuaQuaHan_GiuNguyen()
    {
        var transaction = Pending();

        Assert.False(transaction.ExpireIfDue(Vn(2026, 12, 1, 10, 20)));
        Assert.Equal(PaymentTransactionStatus.ChoThanhToan, transaction.Status);
    }

    [Fact]
    public void ExpireIfDue_DaQuaHan_SangHetHan()
    {
        var transaction = Pending();
        var now = Vn(2026, 12, 1, 10, 40);

        Assert.True(transaction.ExpireIfDue(now));
        Assert.Equal(PaymentTransactionStatus.HetHan, transaction.Status);
        Assert.Equal(now, transaction.CompletedAt);
    }

    [Fact]
    public void ExpireIfDue_DaKetThuc_KhongDoiLai()
    {
        var transaction = Pending();
        transaction.Succeed("MG-00018342", Vn(2026, 12, 1, 10, 15));

        Assert.False(transaction.ExpireIfDue(Vn(2026, 12, 1, 11)));
        Assert.Equal(PaymentTransactionStatus.ThanhCong, transaction.Status);
    }

    /// <summary>FR-151: tạo giao dịch mới — giao dịch cũ còn hạn sang Đã hủy, đã quá hạn sang Hết hạn.</summary>
    [Theory]
    [InlineData(20, PaymentTransactionStatus.DaHuy)]
    [InlineData(30, PaymentTransactionStatus.HetHan)]
    public void Supersede_TheoHan(int minute, PaymentTransactionStatus expected)
    {
        var transaction = Pending();

        transaction.Supersede(Vn(2026, 12, 1, 10, minute));

        Assert.Equal(expected, transaction.Status);
        Assert.NotNull(transaction.CompletedAt);
    }

    // ---------------------------------------------------------------- Kết quả của cổng

    [Fact]
    public void Succeed_GhiMaCuaCongVaThoiDiem()
    {
        var transaction = Pending();
        var now = Vn(2026, 12, 1, 10, 15, 22);

        transaction.Succeed("MG-00018342", now);

        Assert.Equal(PaymentTransactionStatus.ThanhCong, transaction.Status);
        Assert.Equal("MG-00018342", transaction.GatewayTransactionNo);
        Assert.Equal(now, transaction.CompletedAt);
        Assert.Null(transaction.FailureReason);
    }

    [Fact]
    public void Fail_GhiLyDo()
    {
        var transaction = Pending();

        transaction.Fail("Cổng thanh toán báo giao dịch không thành công.", "MG-00018342", Vn(2026, 12, 1, 10, 15));

        Assert.Equal(PaymentTransactionStatus.ThatBai, transaction.Status);
        Assert.Equal("Cổng thanh toán báo giao dịch không thành công.", transaction.FailureReason);
    }

    [Fact]
    public void CancelByGateway_SangDaHuy()
    {
        var transaction = Pending();

        transaction.CancelByGateway("MG-00018342", Vn(2026, 12, 1, 10, 15));

        Assert.Equal(PaymentTransactionStatus.DaHuy, transaction.Status);
    }

    /// <summary>FR-153: giao dịch đã kết thúc không nhận kết quả lần nữa.</summary>
    [Fact]
    public void KetQuaLanHai_NemLoi()
    {
        var transaction = Pending();
        transaction.Succeed("MG-00018342", Vn(2026, 12, 1, 10, 15));

        Assert.Throws<InvalidOperationException>(() => transaction.Succeed("MG-00018342", Vn(2026, 12, 1, 10, 16)));
        Assert.Throws<InvalidOperationException>(
            () => transaction.Fail("Lý do", "MG-00018342", Vn(2026, 12, 1, 10, 16)));
        Assert.Throws<InvalidOperationException>(() => transaction.Supersede(Vn(2026, 12, 1, 10, 16)));
    }

    // ---------------------------------------------------------------- Chữ ký HMAC

    /// <summary>Vector tính độc lập bằng <c>openssl dgst -sha256 -hmac</c> trên đúng chuỗi của api-design mục 9.2.</summary>
    [Fact]
    public void ComputeSignature_KhopVectorTinhDocLap()
    {
        var message = Message();

        Assert.Equal("SR261201A7K2Q9|MG-00018342|2350000|ThanhCong|2026-12-01T03:15:22Z", message.SignedContent);
        Assert.Equal(
            "f12bcf4abd7662e5523e4573e94c62f00e6e646c83deb6d4dd32ff5aaa85a348",
            message.ComputeSignature(Secret));
    }

    /// <summary>Số tiền đọc từ JSON <c>2350000.00</c> vẫn ký thành <c>2350000</c>.</summary>
    [Fact]
    public void SignedContent_SoTienCoPhanLeBangKhong_VietSoNguyen()
        => Assert.Equal(Message().SignedContent, Message(amount: 2_350_000.00m).SignedContent);

    [Fact]
    public void SignedContent_SoTienCoPhanLe_GiuPhanLe()
        => Assert.Contains("|2350000.5|", Message(amount: 2_350_000.5m).SignedContent);

    [Fact]
    public void HasValidSignature_ChuKyDung()
        => Assert.True(Message().SignedWith(Secret).HasValidSignature(Secret));

    [Fact]
    public void HasValidSignature_SaiKhoa_TuChoi()
        => Assert.False(Message().SignedWith("mot-khoa-khac-cung-dai-hon-ba-muoi-hai-ky-tu").HasValidSignature(Secret));

    /// <summary>Security-design mục 4: sửa số tiền hay kết quả sau khi ký thì chữ ký không còn khớp.</summary>
    [Fact]
    public void HasValidSignature_SuaSoTienSauKhiKy_TuChoi()
    {
        var signed = Message().SignedWith(Secret);

        Assert.False((signed with { Amount = 1_000 }).HasValidSignature(Secret));
        Assert.False((signed with { Result = "ThatBai" }).HasValidSignature(Secret));
    }

    [Theory]
    [InlineData("")]
    [InlineData("F12BCF4ABD7662E5523E4573E94C62F00E6E646C83DEB6D4DD32FF5AAA85A348")]
    [InlineData("f12bcf4abd7662e5523e4573e94c62f00e6e646c83deb6d4dd32ff5aaa85a34")]
    public void HasValidSignature_ChuKySaiDang_TuChoi(string signature)
        => Assert.False(Message(signature: signature).HasValidSignature(Secret));

    // ---------------------------------------------------------------- Ghi nhận cho hóa đơn

    [Theory]
    [InlineData(InvoiceStatus.ChuaThanhToan, true)]
    [InlineData(InvoiceStatus.ThanhToanMotPhan, true)]
    [InlineData(InvoiceStatus.QuaHan, true)]
    [InlineData(InvoiceStatus.ChoXacNhan, false)]
    [InlineData(InvoiceStatus.Nhap, false)]
    [InlineData(InvoiceStatus.DaThanhToan, false)]
    [InlineData(InvoiceStatus.DaHuy, false)]
    [InlineData(InvoiceStatus.DaChuyenThanhLy, false)]
    [InlineData(InvoiceStatus.ChoNguoiThueXacNhan, false)]
    [InlineData(InvoiceStatus.ChoHoanCoc, false)]
    public void CanPayViaGateway_TheoTrangThai(InvoiceStatus status, bool expected)
    {
        var invoice = Issued();
        invoice.Status = status;

        Assert.Equal(expected, invoice.CanPayViaGateway);
    }

    [Fact]
    public void RecordGatewayPayment_ChuaThanhToan_DaThanhToanVaMotLuotCongThanhToan()
    {
        var invoice = Issued();
        var transaction = Pending();
        var now = Vn(2026, 12, 1, 10, 15, 22);

        var report = invoice.RecordGatewayPayment(transaction, now);

        Assert.Equal(InvoiceStatus.DaThanhToan, invoice.Status);
        Assert.Equal(2_350_000, invoice.PaidAmount);
        Assert.Equal(0, invoice.RemainingAmount);
        Assert.Equal(now, invoice.SettledAt);

        Assert.Same(report, Assert.Single(invoice.PaymentReports));
        Assert.Equal(PaymentReportSource.CongThanhToan, report.Source);
        Assert.Equal(501, report.PaymentTransactionId);
        Assert.Equal(PaymentReportStatus.DaXacNhan, report.Status);
        Assert.Equal(2_350_000, report.ReportedAmount);
        Assert.Equal(2_350_000, report.ConfirmedAmount);
        Assert.Equal(now, report.ReportedAt);
        Assert.Equal(now, report.ConfirmedAt);
        Assert.Null(report.ProofImageUrl);
        Assert.Null(report.ConfirmedByUserId);
    }

    /// <summary>Đã thu 1.000.000 tiền mặt rồi quá hạn: trả nốt 1.350.000 qua cổng, hóa đơn sang Đã thanh toán.</summary>
    [Fact]
    public void RecordGatewayPayment_QuaHanDaThuMotPhan_TraNotPhanConLai()
    {
        var invoice = Issued();
        var manual = invoice.ReportPayment(1_000_000, "private-documents/x.jpg", Vn(2026, 11, 27, 10));
        invoice.ConfirmPayment(manual, 1_000_000, 24, Vn(2026, 11, 27, 18));
        invoice.MarkOverdue(Vn(2026, 12, 2, 0, 30));
        var transaction = Pending(1_350_000);

        Assert.True(invoice.CanRecordGatewayPayment(1_350_000));

        invoice.RecordGatewayPayment(transaction, Vn(2026, 12, 2, 8));

        Assert.Equal(InvoiceStatus.DaThanhToan, invoice.Status);
        Assert.Equal(2_350_000, invoice.PaidAmount);
        Assert.Equal(2, invoice.PaymentReports.Count);
    }

    /// <summary>FR-152: hóa đơn bị sửa sau khi tạo giao dịch — phần còn phải trả khác số tiền giao dịch.</summary>
    [Fact]
    public void CanRecordGatewayPayment_PhanConLaiKhacSoTienGiaoDich_Sai()
    {
        var invoice = Issued();
        invoice.TotalAmount = 2_500_000;

        Assert.False(invoice.CanRecordGatewayPayment(2_350_000));
        Assert.Throws<InvalidOperationException>(
            () => invoice.RecordGatewayPayment(Pending(), Vn(2026, 12, 1, 10, 15)));
    }

    /// <summary>Security-design mục 4: vừa báo tay vừa trả qua cổng — hóa đơn ở Chờ xác nhận thì không ghi nhận.</summary>
    [Fact]
    public void RecordGatewayPayment_ChoXacNhan_NemLoi()
    {
        var invoice = Issued();
        invoice.ReportPayment(2_350_000, "private-documents/x.jpg", Vn(2026, 12, 1, 10, 12));

        Assert.Throws<InvalidOperationException>(
            () => invoice.RecordGatewayPayment(Pending(), Vn(2026, 12, 1, 10, 15)));
    }

    [Fact]
    public void RecordGatewayPayment_GiaoDichCuaHoaDonKhac_NemLoi()
    {
        var invoice = Issued();
        var transaction = PaymentTransaction.Create(
            PaymentTransactionPurpose.HoaDon, 129, TenantUserId, 2_350_000, CreatedAt);

        Assert.Throws<InvalidOperationException>(
            () => invoice.RecordGatewayPayment(transaction, Vn(2026, 12, 1, 10, 15)));
    }
}
