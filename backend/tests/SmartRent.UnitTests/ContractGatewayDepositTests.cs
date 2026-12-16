using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;

namespace SmartRent.UnitTests;

/// <summary>
/// FR-148, FR-152: ghi nhận tiền cọc khi giao dịch qua cổng thanh toán giả lập thành công (database-design mục 6.4).
/// Hợp đồng 36, cọc 3.000.000 đồng, yêu cầu thuê duyệt lúc 08:00 UTC ngày 01/12 — hạn giữ chỗ hết lúc 08:00 UTC ngày 04/12.
/// </summary>
public class ContractGatewayDepositTests
{
    private const long ContractId = 36;
    private const long TenantUserId = 20;
    private const decimal Deposit = 3_000_000;

    private static readonly DateTimeOffset ApprovedAt = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    private static Contract AwaitingDeposit(decimal depositAmount = Deposit) => new()
    {
        Id = ContractId,
        TenantUserId = TenantUserId,
        Status = ContractStatus.ChoNhanCoc,
        DepositAmount = depositAmount,
        TenantConfirmedAt = ApprovedAt.AddHours(2),
        StartDate = new DateOnly(2026, 12, 15),
        EndDate = new DateOnly(2027, 12, 14),
        RentalRequestId = 5,
        RentalRequest = new RentalRequest
        {
            Id = 5,
            Status = RentalRequestStatus.DaLapHopDong,
            SubmittedAt = ApprovedAt.AddDays(-1),
            ProcessedAt = ApprovedAt
        }
    };

    private static PaymentTransaction DepositTransaction(long contractId = ContractId, decimal amount = Deposit)
        => PaymentTransaction.Create(PaymentTransactionPurpose.TienCoc, contractId, TenantUserId, amount, ApprovedAt.AddHours(3));

    [Fact]
    public void RecordGatewayDeposit_ConHanGiuCho_GhiNhanCocBangCongVaKichHoat()
    {
        var contract = AwaitingDeposit();
        var now = ApprovedAt.AddHours(3).AddMinutes(4);

        contract.RecordGatewayDeposit(DepositTransaction(), now);

        Assert.Equal(ContractStatus.DangHieuLuc, contract.Status);
        Assert.Equal(now, contract.DepositReceivedAt);
        Assert.Equal(PaymentMethod.CongThanhToan, contract.DepositReceivedMethod);
        Assert.Equal(now, contract.ActivatedAt);
    }

    [Fact]
    public void CanRecordGatewayDeposit_DungTienCocVaConHan_Dung()
    {
        var contract = AwaitingDeposit();

        Assert.True(contract.CanRecordGatewayDeposit(3_000_000, ApprovedAt.AddHours(72)));
    }

    [Fact]
    public void CanRecordGatewayDeposit_QuaHanGiuChoMaTacVuChuaHuy_Sai()
    {
        var contract = AwaitingDeposit();

        Assert.False(contract.CanRecordGatewayDeposit(3_000_000, ApprovedAt.AddHours(72).AddSeconds(1)));
    }

    [Fact]
    public void CanRecordGatewayDeposit_ChuSuaTienCocSauKhiTaoGiaoDich_Sai()
    {
        // Giao dịch tạo lúc cọc 3.000.000; Chủ trọ thu hồi, sửa cọc thành 2.500.000, gửi lại và người thuê đồng ý lại.
        var contract = AwaitingDeposit(depositAmount: 2_500_000);

        Assert.False(contract.CanRecordGatewayDeposit(3_000_000, ApprovedAt.AddHours(5)));
    }

    [Theory]
    [InlineData(ContractStatus.Nhap)]
    [InlineData(ContractStatus.ChoNguoiThueXacNhan)]
    [InlineData(ContractStatus.DangHieuLuc)]
    [InlineData(ContractStatus.DaHuy)]
    public void CanRecordGatewayDeposit_KhongConChoNhanCoc_Sai(ContractStatus status)
    {
        // Chủ trọ đã xác nhận cọc tay, đã thu hồi hợp đồng, hoặc hợp đồng đã bị hủy trong lúc người thuê ở trang cổng.
        var contract = AwaitingDeposit();
        contract.Status = status;

        Assert.False(contract.CanRecordGatewayDeposit(3_000_000, ApprovedAt.AddHours(5)));
    }

    [Fact]
    public void RecordGatewayDeposit_KhongConChoNhanCoc_NemLoiKhongDoiGi()
    {
        var contract = AwaitingDeposit();
        contract.Status = ContractStatus.DaHuy;

        Assert.Throws<InvalidOperationException>(
            () => contract.RecordGatewayDeposit(DepositTransaction(), ApprovedAt.AddHours(5)));

        Assert.Equal(ContractStatus.DaHuy, contract.Status);
        Assert.Null(contract.DepositReceivedAt);
        Assert.Null(contract.DepositReceivedMethod);
    }

    [Fact]
    public void RecordGatewayDeposit_GiaoDichCuaHopDongKhac_NemLoi()
    {
        var contract = AwaitingDeposit();

        Assert.Throws<InvalidOperationException>(
            () => contract.RecordGatewayDeposit(DepositTransaction(contractId: 37), ApprovedAt.AddHours(5)));

        Assert.Equal(ContractStatus.ChoNhanCoc, contract.Status);
    }

    [Fact]
    public void RecordGatewayDeposit_GiaoDichHoaDon_NemLoi()
    {
        var contract = AwaitingDeposit();
        var invoiceTransaction = PaymentTransaction.Create(
            PaymentTransactionPurpose.HoaDon, ContractId, TenantUserId, Deposit, ApprovedAt.AddHours(3));

        Assert.Throws<InvalidOperationException>(
            () => contract.RecordGatewayDeposit(invoiceTransaction, ApprovedAt.AddHours(5)));
    }
}
