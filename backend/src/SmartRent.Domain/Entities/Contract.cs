using SmartRent.Domain.Enums;

namespace SmartRent.Domain.Entities;

/// <summary>
/// Hợp đồng thuê. Giá và phí được chốt cứng tại thời điểm tạo — sửa giá ở mức phòng
/// sau đó không ảnh hưởng tới hợp đồng này.
/// Chỉ có tối đa một hợp đồng đang chiếm dụng một phòng tại một thời điểm.
/// </summary>
public class Contract
{
    /// <summary>Hợp đồng chưa có hiệu lực: phòng đang được giữ chỗ cho hợp đồng này (BR-28).</summary>
    public static readonly ContractStatus[] AwaitingActivationStatuses =
        [ContractStatus.Nhap, ContractStatus.ChoNguoiThueXacNhan, ContractStatus.ChoNhanCoc];

    /// <summary>Hợp đồng Đang hiệu lực chuyển Sắp hết hạn khi còn từ chừng này ngày trở xuống tới ngày kết thúc.</summary>
    public const int ExpiringSoonDays = 15;

    /// <summary>Thông báo trả phòng gửi trước ít hơn chừng này ngày vẫn được nhận, nhưng có thể bị phí phạt (FR-87).</summary>
    public const int MinimumMoveOutNoticeDays = 30;

    /// <summary>Hợp đồng đang chiếm dụng phòng — mỗi phòng tối đa một hợp đồng ở các trạng thái này (BR-07).</summary>
    public static readonly ContractStatus[] OccupyingStatuses =
        [ContractStatus.DangHieuLuc, ContractStatus.SapHetHan, ContractStatus.DangThanhLy];

    public long Id { get; set; }

    public long RoomId { get; set; }

    public Room Room { get; set; } = null!;

    /// <summary>Người đứng tên, chịu toàn bộ nghĩa vụ tài chính.</summary>
    public long TenantUserId { get; set; }

    public long? RentalRequestId { get; set; }

    public RentalRequest? RentalRequest { get; set; }

    public decimal RentPrice { get; set; }

    public decimal ElectricityUnitPrice { get; set; }

    public decimal WaterUnitPrice { get; set; }

    /// <summary>Bắt buộc ghi nhận; giá trị 0 được chấp nhận nếu hai bên thỏa thuận không cọc.</summary>
    public decimal DepositAmount { get; set; }

    /// <summary>Chỉ số điện lúc bàn giao phòng — chỉ số cũ của hóa đơn đầu tiên (BR-14).</summary>
    public decimal InitialElectricityIndex { get; set; }

    /// <summary>Chỉ số nước lúc bàn giao phòng — chỉ số cũ của hóa đơn đầu tiên (BR-14).</summary>
    public decimal InitialWaterIndex { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    /// <summary>Số ngày được phép thanh toán kể từ khi hóa đơn phát hành.</summary>
    public int PaymentDueDays { get; set; }

    public ContractStatus Status { get; set; }

    /// <summary>Thời điểm người thuê đồng ý điều khoản.</summary>
    public DateTimeOffset? TenantConfirmedAt { get; set; }

    /// <summary>Thời điểm nhận cọc thực tế do Chủ trọ nhập, không sau thời điểm xác nhận.</summary>
    public DateTimeOffset? DepositReceivedAt { get; set; }

    public PaymentMethod? DepositReceivedMethod { get; set; }

    /// <summary>
    /// Số tiền cọc đã hoàn. Server tính khi Chủ trọ hủy (toàn bộ cọc) và khi hóa đơn thanh lý có số dư âm
    /// (phần cọc dư); Chủ trọ nhập, trong khoảng 0 tới tiền cọc, khi Người thuê hủy (BR-22).
    /// </summary>
    public decimal? DepositRefundedAmount { get; set; }

    public DateTimeOffset? DepositRefundedAt { get; set; }

    public PaymentMethod? DepositRefundMethod { get; set; }

    /// <summary>Lý do giữ lại cọc — bắt buộc khi Người thuê hủy và số hoàn nhỏ hơn tiền cọc.</summary>
    public string? DepositRefundNote { get; set; }

    /// <summary>Chỉ có giá trị khi cả hai điều kiện hiệu lực đã hoàn tất.</summary>
    public DateTimeOffset? ActivatedAt { get; set; }

    public DateTimeOffset? MoveOutNoticeAt { get; set; }

    /// <summary>Bên gửi thông báo trả phòng — căn cứ cho phí phạt (BR-22).</summary>
    public long? MoveOutNoticeByUserId { get; set; }

    public DateOnly? ExpectedMoveOutDate { get; set; }

    public DateTimeOffset? TerminatedAt { get; set; }

    public string? TerminationReason { get; set; }

    /// <summary>Bắt buộc có giá trị khi <see cref="Status"/> là DaHuy.</summary>
    public string? CancelReason { get; set; }

    /// <summary>Bên hủy hợp đồng; null khi hệ thống tự hủy do hết hạn giữ chỗ.</summary>
    public long? CancelledByUserId { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    /// <summary>
    /// Lý do người thuê yêu cầu sửa ở lần gần nhất (FR-84); lần sau ghi đè lần trước, Chủ trọ gửi lại thì xóa.
    /// </summary>
    public string? ChangeRequestReason { get; set; }

    /// <summary>Thời điểm người thuê yêu cầu sửa ở lần gần nhất; xóa cùng lý do khi Chủ trọ gửi lại.</summary>
    public DateTimeOffset? ChangeRequestedAt { get; set; }

    public ICollection<ContractServiceFee> ServiceFees { get; set; } = [];

    public ICollection<ContractOccupant> Occupants { get; set; } = [];

    public ICollection<Invoice> Invoices { get; set; } = [];

    public bool IsAwaitingActivation => AwaitingActivationStatuses.Contains(Status);

    /// <summary>Đã kết thúc vòng đời: đã thanh lý hoặc đã hủy.</summary>
    public bool IsClosed => Status is ContractStatus.DaThanhLy or ContractStatus.DaHuy;

    /// <summary>
    /// Hạn giữ chỗ của hợp đồng chưa có hiệu lực — 72 giờ kể từ khi duyệt yêu cầu thuê gốc.
    /// Cần nạp <see cref="RentalRequest"/>; quên nạp thì ném lỗi, vì trả null sẽ khiến hợp đồng quá hạn vẫn thao tác được.
    /// </summary>
    public DateTimeOffset? HoldDeadline
    {
        get
        {
            if (!IsAwaitingActivation || RentalRequestId is null)
            {
                return null;
            }

            if (RentalRequest is null)
            {
                throw new InvalidOperationException(
                    $"Hợp đồng {Id}: chưa nạp RentalRequest nên không tính được hạn giữ chỗ. Thêm .Include(c => c.RentalRequest).");
            }

            return RentalRequest.HoldDeadline;
        }
    }

    /// <summary>
    /// Hợp đồng chưa hiệu lực đã quá hạn giữ chỗ. Thao tác của người dùng tự kiểm tra hạn,
    /// không chờ tác vụ định kỳ hủy hợp đồng.
    /// </summary>
    public bool IsHoldExpired(DateTimeOffset now) => HoldDeadline is { } deadline && now > deadline;

    /// <summary>
    /// BR-14, FR-38: chỉ số cũ của hóa đơn kế tiếp — chỉ số mới của hóa đơn chưa hủy gần nhất, hoặc chỉ số lúc bàn giao
    /// nếu hợp đồng chưa có hóa đơn nào chưa hủy. Server tự điền, không nhận từ client (security-design mục 5.2).
    /// Hóa đơn thanh lý, nếu có, là lần chốt số cuối cùng của hợp đồng: kỳ của nó có thể nằm trong tháng đã có hóa đơn
    /// định kỳ (FR-93) nên không xếp theo ngày cuối kỳ được. Các hóa đơn còn lại xếp theo ngày cuối kỳ.
    /// </summary>
    /// <param name="invoices">Các hóa đơn của hợp đồng này; hóa đơn Đã hủy được bỏ qua.</param>
    public (decimal Electricity, decimal Water) LatestMeterIndexes(IEnumerable<Invoice> invoices)
    {
        var latest = invoices
            .Where(i => i.Status != InvoiceStatus.DaHuy)
            .OrderByDescending(i => i.Type == InvoiceType.ThanhLy)
            .ThenByDescending(i => i.PeriodEnd)
            .ThenByDescending(i => i.Id)
            .FirstOrDefault();

        return latest is null
            ? (InitialElectricityIndex, InitialWaterIndex)
            : (latest.CurrentElectricityIndex, latest.CurrentWaterIndex);
    }

    /// <summary>
    /// FR-91: lập được hóa đơn định kỳ khi hợp đồng ở Đang hiệu lực, Sắp hết hạn hoặc Đang thanh lý và đã tới ngày bắt
    /// đầu. Hợp đồng qua ngày kết thúc mà chưa có thông báo trả phòng vẫn lập được (FR-88).
    /// </summary>
    /// <param name="today">Ngày hiện tại theo lịch Việt Nam.</param>
    public bool CanCreatePeriodicInvoice(DateOnly today)
        => OccupyingStatuses.Contains(Status) && today >= StartDate;

    /// <summary>
    /// BR-15, BR-17, FR-91: kỳ của hóa đơn định kỳ kế tiếp — tháng liền sau kỳ của hóa đơn định kỳ chưa hủy gần nhất,
    /// hoặc từ ngày bắt đầu hợp đồng tới cuối tháng đó nếu chưa có. Hóa đơn thanh lý không tính: hợp đồng đã có hóa đơn
    /// thanh lý thì không lập thêm hóa đơn định kỳ, service kiểm tra riêng.
    /// </summary>
    /// <param name="invoices">Các hóa đơn của hợp đồng này; hóa đơn Đã hủy được bỏ qua.</param>
    public BillingPeriod NextBillingPeriod(IEnumerable<Invoice> invoices)
    {
        var latest = LatestPeriodicInvoice(invoices);

        return latest is null
            ? BillingPeriod.First(StartDate)
            : new BillingPeriod(latest.PeriodStart, latest.PeriodEnd).Next();
    }

    /// <summary>
    /// Hóa đơn định kỳ chưa hủy có kỳ muộn nhất, null khi chưa có. Chỉ hóa đơn này được sửa hoặc hủy (FR-49, FR-52):
    /// sửa hóa đơn cũ hơn làm gãy chuỗi chỉ số của BR-14. Mỗi kỳ chỉ có một hóa đơn định kỳ chưa hủy (BR-17).
    /// </summary>
    /// <param name="invoices">Các hóa đơn của hợp đồng này; hóa đơn Đã hủy và hóa đơn thanh lý được bỏ qua.</param>
    public Invoice? LatestPeriodicInvoice(IEnumerable<Invoice> invoices)
        => invoices
            .Where(i => i.Type == InvoiceType.DinhKy && i.Status != InvoiceStatus.DaHuy)
            .MaxBy(i => i.PeriodEnd);

    /// <summary>
    /// FR-88, FR-91: hợp đồng đang thanh lý không lập hóa đơn định kỳ cho tháng chứa ngày trả phòng dự kiến và các tháng
    /// sau đó — phần đó thuộc hóa đơn thanh lý. Tháng sau tháng trả phòng xuất hiện khi hóa đơn tháng trả phòng đã lập
    /// trước khi có thông báo.
    /// </summary>
    public bool IsPeriodicInvoiceBlockedByMoveOut(BillingPeriod period)
        => Status == ContractStatus.DangThanhLy
           && ExpectedMoveOutDate is { } expected
           && period.IsInOrAfterMoveOutMonth(expected);

    /// <summary>Đã hủy, đã nhận cọc mà Chủ trọ chưa ghi nhận hoàn cọc.</summary>
    public bool IsAwaitingDepositRefund
        => Status == ContractStatus.DaHuy && DepositReceivedAt is not null && DepositRefundedAt is null;

    public bool WasCancelledByTenant => Status == ContractStatus.DaHuy && CancelledByUserId == TenantUserId;

    /// <summary>Chủ trọ gửi được hợp đồng cho người thuê khi hợp đồng còn Nháp và chưa quá hạn giữ chỗ.</summary>
    public bool CanSend(DateTimeOffset now)
        => Status == ContractStatus.Nhap && !IsHoldExpired(now);

    /// <summary>
    /// Người thuê đồng ý hoặc yêu cầu chỉnh sửa được khi hợp đồng đang chờ mình xác nhận và chưa quá hạn giữ chỗ.
    /// </summary>
    public bool CanConfirmByTenant(DateTimeOffset now)
        => Status == ContractStatus.ChoNguoiThueXacNhan && !IsHoldExpired(now);

    /// <summary>FR-84: cùng điều kiện với <see cref="CanConfirmByTenant"/>.</summary>
    public bool CanRequestChanges(DateTimeOffset now) => CanConfirmByTenant(now);

    /// <summary>
    /// BP-06: Nháp → Chờ người thuê xác nhận. Gửi lại là khép lượt sửa người thuê yêu cầu (FR-84), nên xóa lý do — để lần
    /// Chủ trọ tự thu hồi sau đó (FR-102) không hiện lại lý do cũ như một yêu cầu mới.
    /// </summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanSend"/> sai — lỗi lập trình.</exception>
    public void Send(DateTimeOffset now)
    {
        EnsureAllowed(CanSend(now), nameof(Send));

        Status = ContractStatus.ChoNguoiThueXacNhan;
        ChangeRequestReason = null;
        ChangeRequestedAt = null;
    }

    /// <summary>
    /// FR-84: người thuê yêu cầu chỉnh sửa; hợp đồng về Nháp để Chủ trọ sửa rồi gửi lại.
    /// Lý do và thời điểm gửi ghi đè lần yêu cầu trước.
    /// </summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanRequestChanges"/> sai — lỗi lập trình.</exception>
    public void RequestChanges(string reason, DateTimeOffset now)
    {
        EnsureAllowed(CanRequestChanges(now), nameof(RequestChanges));

        Status = ContractStatus.Nhap;
        ChangeRequestReason = reason;
        ChangeRequestedAt = now;
    }

    /// <summary>
    /// BR-21: Chủ trọ xác nhận cọc chỉ sau khi người thuê đã đồng ý — hợp đồng ở Chờ nhận cọc,
    /// có thời điểm người thuê xác nhận — và chưa quá hạn giữ chỗ.
    /// </summary>
    public bool CanConfirmDeposit(DateTimeOffset now)
        => Status == ContractStatus.ChoNhanCoc && TenantConfirmedAt is not null && !IsHoldExpired(now);

    /// <summary>
    /// BR-26, FR-79: người thuê còn chuyển khoản tiền cọc được — hợp đồng chờ nhận cọc, có tiền cọc và chưa quá hạn giữ
    /// chỗ. Quá hạn thì Chủ trọ không xác nhận cọc được nữa (<see cref="CanConfirmDeposit"/>), kể cả khi tác vụ định kỳ
    /// chưa hủy hợp đồng, nên không đưa mã chuyển khoản.
    /// </summary>
    public bool CanTransferDeposit(DateTimeOffset now)
        => Status == ContractStatus.ChoNhanCoc && DepositAmount > 0 && !IsHoldExpired(now);

    /// <summary>FR-102: chỉ thu hồi hợp đồng đã gửi mà chưa có hiệu lực, và chưa quá hạn giữ chỗ.</summary>
    public bool CanRecall(DateTimeOffset now)
        => Status is (ContractStatus.ChoNguoiThueXacNhan or ContractStatus.ChoNhanCoc) && !IsHoldExpired(now);

    /// <summary>
    /// BR-21: người thuê đồng ý điều khoản. Tiền cọc bằng 0 thì hợp đồng có hiệu lực ngay;
    /// ngược lại chờ Chủ trọ xác nhận nhận cọc.
    /// </summary>
    /// <returns><c>true</c> khi hợp đồng vừa chuyển sang Đang hiệu lực.</returns>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanConfirmByTenant"/> sai — lỗi lập trình.</exception>
    public bool ConfirmByTenant(DateTimeOffset now)
    {
        EnsureAllowed(CanConfirmByTenant(now), nameof(ConfirmByTenant));

        TenantConfirmedAt = now;

        if (DepositAmount > 0)
        {
            Status = ContractStatus.ChoNhanCoc;
            return false;
        }

        Activate(now);
        return true;
    }

    /// <summary>BR-21: Chủ trọ xác nhận đã nhận cọc sau khi người thuê đã đồng ý; hợp đồng có hiệu lực.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanConfirmDeposit"/> sai — lỗi lập trình.</exception>
    public void ConfirmDeposit(DateTimeOffset receivedAt, PaymentMethod method, DateTimeOffset now)
    {
        EnsureAllowed(CanConfirmDeposit(now), nameof(ConfirmDeposit));

        DepositReceivedAt = receivedAt;
        DepositReceivedMethod = method;
        Activate(now);
    }

    /// <summary>
    /// FR-152: kết quả thành công của giao dịch cọc qua cổng chỉ được ghi nhận khi hợp đồng vẫn ở điều kiện Chủ trọ xác
    /// nhận cọc được (<see cref="CanConfirmDeposit"/>) và tiền cọc bằng đúng số tiền của giao dịch — Chủ trọ đã xác nhận
    /// cọc tay, đã thu hồi hay sửa cọc, hợp đồng bị hủy hay quá hạn giữ chỗ thì không.
    /// </summary>
    public bool CanRecordGatewayDeposit(decimal amount, DateTimeOffset now)
        => CanConfirmDeposit(now) && DepositAmount > 0 && DepositAmount == amount;

    /// <summary>
    /// FR-148, BR-21: giao dịch cọc qua cổng thành công — cọc được ghi nhận với thời điểm nhận là lúc ghi nhận (bằng thời
    /// điểm giao dịch rời ChoThanhToan) và hình thức Cổng thanh toán; hợp đồng có hiệu lực như khi Chủ trọ xác nhận cọc
    /// (database-design mục 6.4).
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Gọi khi giao dịch không phải giao dịch cọc của hợp đồng này hoặc <see cref="CanRecordGatewayDeposit"/> sai — lỗi lập
    /// trình.
    /// </exception>
    public void RecordGatewayDeposit(PaymentTransaction transaction, DateTimeOffset now)
    {
        EnsureAllowed(
            transaction.Purpose == PaymentTransactionPurpose.TienCoc
            && transaction.ContractId == Id
            && CanRecordGatewayDeposit(transaction.Amount, now),
            nameof(RecordGatewayDeposit));

        DepositReceivedAt = now;
        DepositReceivedMethod = PaymentMethod.CongThanhToan;
        Activate(now);
    }

    /// <summary>BP-06 A6: Chủ trọ thu hồi để sửa; lần đồng ý trước đó của người thuê bị bỏ.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanRecall"/> sai — lỗi lập trình.</exception>
    public void Recall(DateTimeOffset now)
    {
        EnsureAllowed(CanRecall(now), nameof(Recall));

        Status = ContractStatus.Nhap;
        TenantConfirmedAt = null;
    }

    /// <summary>
    /// BR-22: chỉ hủy được trước ngày bắt đầu — hợp đồng chưa hiệu lực, hoặc đã hiệu lực mà chưa tới
    /// <see cref="StartDate"/>. Hợp đồng đã bắt đầu chỉ kết thúc qua thanh lý.
    /// </summary>
    /// <param name="today">Ngày hiện tại theo lịch Việt Nam.</param>
    public bool CanBeCancelled(DateOnly today)
        => IsAwaitingActivation || (Status == ContractStatus.DangHieuLuc && today < StartDate);

    /// <summary>
    /// Tác vụ định kỳ (architecture mục 7): hợp đồng Đang hiệu lực đã tới ngày bắt đầu, còn
    /// <see cref="ExpiringSoonDays"/> ngày hoặc ít hơn tới ngày kết thúc. Hợp đồng đang thanh lý không bị đổi.
    /// Chưa tới ngày bắt đầu thì chưa đánh dấu, để hợp đồng ngắn vẫn hủy được (<see cref="CanBeCancelled"/>).
    /// </summary>
    /// <param name="today">Ngày hiện tại theo lịch Việt Nam.</param>
    public bool ShouldMarkExpiringSoon(DateOnly today)
        => Status == ContractStatus.DangHieuLuc
           && today >= StartDate
           && EndDate.DayNumber - today.DayNumber <= ExpiringSoonDays;

    /// <exception cref="InvalidOperationException">Gọi khi <see cref="ShouldMarkExpiringSoon"/> sai — lỗi lập trình.</exception>
    public void MarkExpiringSoon(DateOnly today)
    {
        EnsureAllowed(ShouldMarkExpiringSoon(today), nameof(MarkExpiringSoon));

        Status = ContractStatus.SapHetHan;
    }

    /// <param name="cancelledByUserId">Bên hủy; null khi hệ thống tự hủy do hết hạn giữ chỗ.</param>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanBeCancelled"/> sai — lỗi lập trình.</exception>
    public void Cancel(long? cancelledByUserId, string reason, DateTimeOffset now)
    {
        EnsureAllowed(CanBeCancelled(VietnamTime.DateOf(now)), nameof(Cancel));

        Status = ContractStatus.DaHuy;
        CancelReason = reason;
        CancelledByUserId = cancelledByUserId;
        CancelledAt = now;
    }

    /// <summary>
    /// FR-53: một trong hai bên gửi thông báo trả phòng khi hợp đồng đã tới ngày bắt đầu và đang
    /// Đang hiệu lực hoặc Sắp hết hạn. Trước ngày bắt đầu thì hủy hợp đồng, không đi luồng thanh lý.
    /// </summary>
    /// <param name="today">Ngày hiện tại theo lịch Việt Nam.</param>
    public bool CanSendMoveOutNotice(DateOnly today)
        => Status is ContractStatus.DangHieuLuc or ContractStatus.SapHetHan && today >= StartDate;

    /// <summary>
    /// FR-137: Người thuê báo được sự cố khi đang ở trong phòng — hợp đồng Đang hiệu lực hoặc Sắp hết hạn đã tới
    /// ngày bắt đầu, hoặc Đang thanh lý mà chưa qua ngày trả phòng dự kiến. Đã dọn đi thì hư hỏng ghi vào bảng thanh lý.
    /// </summary>
    /// <param name="today">Ngày hiện tại theo lịch Việt Nam.</param>
    public bool CanReportMaintenance(DateOnly today) => Status switch
    {
        ContractStatus.DangHieuLuc or ContractStatus.SapHetHan => today >= StartDate,
        ContractStatus.DangThanhLy => ExpectedMoveOutDate is { } moveOut && today <= moveOut,
        _ => false
    };

    /// <summary>FR-53, FR-87: ghi bên gửi — căn cứ cho phí phạt — và chuyển hợp đồng sang Đang thanh lý.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanSendMoveOutNotice"/> sai — lỗi lập trình.</exception>
    public void SendMoveOutNotice(long senderUserId, DateOnly expectedMoveOutDate, string reason, DateTimeOffset now)
    {
        EnsureAllowed(CanSendMoveOutNotice(VietnamTime.DateOf(now)), nameof(SendMoveOutNotice));

        Status = ContractStatus.DangThanhLy;
        MoveOutNoticeAt = now;
        MoveOutNoticeByUserId = senderUserId;
        ExpectedMoveOutDate = expectedMoveOutDate;
        TerminationReason = reason;
    }

    /// <summary>Số ngày báo trước: từ ngày gửi thông báo (giờ Việt Nam) tới ngày trả phòng dự kiến.</summary>
    public int? MoveOutNoticeDays
        => MoveOutNoticeAt is { } noticeAt && ExpectedMoveOutDate is { } moveOutDate
            ? moveOutDate.DayNumber - VietnamTime.DateOf(noticeAt).DayNumber
            : null;

    /// <summary>
    /// BR-22, FR-87: hóa đơn thanh lý chỉ được có phí phạt khi người thuê là bên gửi, báo trước ít hơn
    /// <see cref="MinimumMoveOutNoticeDays"/> ngày và trả phòng trước ngày kết thúc.
    /// </summary>
    public bool IsMoveOutPenaltyAllowed
        => MoveOutNoticeByUserId == TenantUserId
           && MoveOutNoticeDays < MinimumMoveOutNoticeDays
           && ExpectedMoveOutDate < EndDate;

    /// <summary>
    /// FR-93: ngày trả phòng thực tế thuộc tháng sau tháng của ngày trả phòng dự kiến — người thuê ở lại quá tháng dự
    /// kiến. Tháng dự kiến bị chặn lập hóa đơn định kỳ (FR-91), nên chỉ lập được hóa đơn thanh lý sau khi bên đã gửi rút
    /// thông báo rồi gửi lại với ngày trả phòng mới (FR-98). Chưa có thông báo trả phòng thì sai.
    /// </summary>
    public bool IsMoveOutAfterExpectedMonth(DateOnly moveOutDate)
        => ExpectedMoveOutDate is { } expected
           && (moveOutDate.Year, moveOutDate.Month).CompareTo((expected.Year, expected.Month)) > 0;

    /// <summary>FR-98: chỉ bên đã gửi được rút, khi hợp đồng đang thanh lý và Chủ trọ chưa lập hóa đơn thanh lý.</summary>
    public bool CanWithdrawMoveOutNotice(long userId, bool hasSettlementInvoice)
        => Status == ContractStatus.DangThanhLy && MoveOutNoticeByUserId == userId && !hasSettlementInvoice;

    /// <summary>
    /// BP-10 A4: xóa thông báo trả phòng; hợp đồng về Sắp hết hạn nếu còn <see cref="ExpiringSoonDays"/> ngày
    /// hoặc ít hơn tới ngày kết thúc — kể cả khi đã qua ngày kết thúc — ngược lại về Đang hiệu lực.
    /// </summary>
    /// <param name="today">Ngày hiện tại theo lịch Việt Nam.</param>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanWithdrawMoveOutNotice"/> sai — lỗi lập trình.</exception>
    public void WithdrawMoveOutNotice(long userId, bool hasSettlementInvoice, DateOnly today)
    {
        EnsureAllowed(CanWithdrawMoveOutNotice(userId, hasSettlementInvoice), nameof(WithdrawMoveOutNotice));

        Status = EndDate.DayNumber - today.DayNumber <= ExpiringSoonDays
            ? ContractStatus.SapHetHan
            : ContractStatus.DangHieuLuc;
        MoveOutNoticeAt = null;
        MoveOutNoticeByUserId = null;
        ExpectedMoveOutDate = null;
        TerminationReason = null;
    }

    /// <summary>FR-59: chỉ hoàn tất thanh lý hợp đồng Đang thanh lý; bảng thanh lý đã khóa do service kiểm tra.</summary>
    public bool CanCompleteSettlement => Status == ContractStatus.DangThanhLy;

    /// <summary>FR-59: hợp đồng Đang thanh lý → Đã thanh lý, ghi thời điểm hoàn tất.</summary>
    /// <exception cref="InvalidOperationException">Gọi khi <see cref="CanCompleteSettlement"/> sai — lỗi lập trình.</exception>
    public void CompleteSettlement(DateTimeOffset now)
    {
        EnsureAllowed(CanCompleteSettlement, nameof(CompleteSettlement));

        Status = ContractStatus.DaThanhLy;
        TerminatedAt = now;
    }

    /// <summary>
    /// FR-58, FR-86: hóa đơn thanh lý số dư âm — số hoàn do hệ thống tính bằng phần cọc dư; thời điểm và hình thức do
    /// Chủ trọ nhập.
    /// </summary>
    public void RecordSettlementRefund(decimal amount, DateTimeOffset refundedAt, PaymentMethod method)
    {
        DepositRefundedAmount = amount;
        DepositRefundedAt = refundedAt;
        DepositRefundMethod = method;
    }

    private void Activate(DateTimeOffset now)
    {
        Status = ContractStatus.DangHieuLuc;
        ActivatedAt = now;
    }

    /// <summary>
    /// Service phải kiểm tra điều kiện bằng các hàm Can... và trả 409 trước khi đổi trạng thái;
    /// tới được đây mà điều kiện sai là lỗi lập trình, không phải lỗi nghiệp vụ.
    /// </summary>
    private void EnsureAllowed(bool allowed, string operation)
    {
        if (!allowed)
        {
            throw new InvalidOperationException($"Hợp đồng {Id} ở trạng thái {Status}: không thực hiện được {operation}.");
        }
    }
}
