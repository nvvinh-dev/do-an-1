using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using SmartRent.Api.Contracts;
using SmartRent.Domain;
using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;
using SmartRent.Infrastructure.Payments;
using SmartRent.Infrastructure.Persistence;

namespace SmartRent.Api.Services;

/// <summary>
/// Cổng thanh toán giả lập — BR-29, api-design mục 9.2. Người thuê đứng tên tạo giao dịch cho một hóa đơn hoặc tiền cọc
/// của một hợp đồng; số tiền do server tính. Kết quả cổng gửi về chỉ được tin sau khi kiểm chữ ký HMAC, rồi được ghi nhận
/// trong một transaction có khóa dòng giao dịch. Giao dịch không phải của người gọi trả 404 như không tồn tại.
/// </summary>
public class PaymentService
{
    /// <summary>Tên bên bán hiện trên trang cổng.</summary>
    private const string MerchantName = "SmartRent";

    private const string TransactionNotFoundMessage = "Không tìm thấy giao dịch.";

    private readonly AppDbContext _db;
    private readonly AuditLogger _auditLogger;
    private readonly Notifier _notifier;
    private readonly MockGateway _mockGateway;
    private readonly PaymentGatewayOptions _options;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        AppDbContext db,
        AuditLogger auditLogger,
        Notifier notifier,
        MockGateway mockGateway,
        IOptions<PaymentGatewayOptions> options,
        ILogger<PaymentService> logger)
    {
        _db = db;
        _auditLogger = auditLogger;
        _notifier = notifier;
        _mockGateway = mockGateway;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// <c>Mode</c> = <c>Off</c>: endpoint cổng giả lập và nhận kết quả trả 404, tạo giao dịch trả 409,
    /// <c>gatewayPaymentAvailable</c> luôn <c>false</c>.
    /// </summary>
    public bool IsGatewayEnabled => _options.IsEnabled;

    /// <summary>
    /// FR-148, FR-149, FR-151: tạo giao dịch <c>ChoThanhToan</c> hạn 15 phút. Khoản đang có giao dịch chờ thì giao dịch cũ
    /// sang Đã hủy (hoặc Hết hạn) trong cùng transaction. Không ghi nhật ký, không gửi thông báo — chưa có tiền nào được ghi
    /// nhận.
    /// </summary>
    public async Task<ServiceResult<PaymentTransactionResponse>> CreateAsync(
        long tenantUserId,
        CreatePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!IsGatewayEnabled)
        {
            return ServiceResult<PaymentTransactionResponse>.Fail(
                StatusCodes.Status409Conflict, "Cổng thanh toán đang tắt.");
        }

        var now = DateTimeOffset.UtcNow;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var payable = request.InvoiceId is { } invoiceId
            ? await PrepareInvoicePaymentAsync(tenantUserId, invoiceId, cancellationToken)
            : await PrepareDepositPaymentAsync(tenantUserId, request.ContractId!.Value, now, cancellationToken);

        if (!payable.Succeeded)
        {
            return ServiceResult<PaymentTransactionResponse>.Fail(payable.StatusCode, payable.Error!);
        }

        var (purpose, targetId, amount, pending) = payable.Value!;

        // Giao dịch đang chờ được khóa và nạp trong cùng một câu lệnh ở bước chuẩn bị, rồi mới khóa và đọc hóa đơn hoặc
        // hợp đồng: kết quả của giao dịch cũ không chen vào giữa, giao dịch vừa ghi nhận tiền không bị ghi đè thành Đã hủy,
        // và khoản vừa được trả không tạo được giao dịch mới.
        foreach (var old in pending)
        {
            old.Supersede(now);
        }

        var created = PaymentTransaction.Create(purpose, targetId, tenantUserId, amount, now);

        try
        {
            // Lưu giao dịch cũ trước: unique index "mỗi khoản một giao dịch đang chờ" kiểm từng câu lệnh, thêm dòng mới
            // trước khi cập nhật dòng cũ sẽ vi phạm.
            if (pending.Count > 0)
            {
                await _db.SaveChangesAsync(cancellationToken);
            }

            _db.PaymentTransactions.Add(created);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Hai request tạo song song cho cùng một khoản khi chưa có giao dịch chờ nào để khóa (api-design mục 9.2).
            return ServiceResult<PaymentTransactionResponse>.Fail(
                StatusCodes.Status409Conflict,
                "Khoản này vừa có giao dịch khác được tạo. Tải lại trang rồi thử lại.");
        }

        await transaction.CommitAsync(cancellationToken);

        return ServiceResult<PaymentTransactionResponse>.Ok(ResponseOf(created));
    }

    /// <summary>
    /// Trạng thái giao dịch cho trang kết quả, chỉ người tạo giao dịch xem được. Còn ChoThanhToan mà đã quá hạn thì chuyển
    /// Hết hạn rồi trả trạng thái mới (FR-151).
    /// </summary>
    public async Task<ServiceResult<PaymentTransactionResponse>> GetAsync(
        long tenantUserId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var found = await FindOwnedAsync(tenantUserId, code, cancellationToken);

        return found is null
            ? ServiceResult<PaymentTransactionResponse>.Fail(StatusCodes.Status404NotFound, TransactionNotFoundMessage)
            : ServiceResult<PaymentTransactionResponse>.Ok(ResponseOf(found));
    }

    /// <summary>
    /// Thông tin trang cổng giả lập: số tiền và mô tả khoản do server dựng. Quyền và cách kiểm hạn như
    /// <see cref="GetAsync"/>; giao dịch đã kết thúc vẫn trả về để trang cổng báo giao dịch đã kết thúc.
    /// </summary>
    public async Task<ServiceResult<MockGatewaySessionResponse>> GetMockSessionAsync(
        long tenantUserId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var found = await FindOwnedAsync(tenantUserId, code, cancellationToken);

        if (found is null)
        {
            return ServiceResult<MockGatewaySessionResponse>.Fail(
                StatusCodes.Status404NotFound, TransactionNotFoundMessage);
        }

        return ServiceResult<MockGatewaySessionResponse>.Ok(new MockGatewaySessionResponse(
            found.Code,
            MerchantName,
            await DescribeAsync(found, cancellationToken),
            found.Amount,
            found.Status,
            found.ExpiresAt));
    }

    /// <summary>
    /// Người thuê chọn kết quả trên trang cổng giả lập. Cổng dựng kết quả, ký bằng khóa bí mật rồi đưa vào đúng hàm xử lý
    /// của <c>POST /payments/ipn</c> — kể cả bước kiểm chữ ký. Giao dịch không còn chờ trả 409; đã quá hạn thì chuyển Hết hạn
    /// và trả 409.
    /// </summary>
    public async Task<ServiceResult<PaymentResultResponse>> CompleteMockSessionAsync(
        long tenantUserId,
        string code,
        PaymentGatewayResult result,
        CancellationToken cancellationToken = default)
    {
        var found = await _db.PaymentTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code == code && t.PayerUserId == tenantUserId, cancellationToken);

        if (found is null)
        {
            return ServiceResult<PaymentResultResponse>.Fail(StatusCodes.Status404NotFound, TransactionNotFoundMessage);
        }

        var now = DateTimeOffset.UtcNow;

        if (found.IsPending && found.IsExpired(now))
        {
            await ExpireAsync(code, cancellationToken);

            return ServiceResult<PaymentResultResponse>.Fail(
                StatusCodes.Status409Conflict, "Giao dịch đã hết hạn. Tạo giao dịch mới để thanh toán.");
        }

        if (!found.IsPending)
        {
            return ServiceResult<PaymentResultResponse>.Fail(
                StatusCodes.Status409Conflict, "Giao dịch đã kết thúc, không chọn lại kết quả được.");
        }

        var message = _mockGateway.BuildSignedResult(found.Code, found.Amount, result, now);

        return await ProcessGatewayResultAsync(message, clientIp: null, cancellationToken);
    }

    /// <summary>
    /// <c>POST /payments/ipn</c> và cổng giả lập dùng chung hàm này (api-design mục 9.2, "Xử lý, theo thứ tự"). Chữ ký sai
    /// trả 400 và không đổi gì (FR-152). Giao dịch được khóa dòng; giao dịch đã kết thúc trả trạng thái hiện có, không xử lý
    /// lại (FR-153). Kết quả sai nghiệp vụ vẫn trả 200 — giao dịch sang Thất bại kèm lý do. Thành công thì ghi nhận tiền,
    /// nhật ký và thông báo trong cùng transaction.
    /// </summary>
    public async Task<ServiceResult<PaymentResultResponse>> ProcessGatewayResultAsync(
        PaymentGatewayMessage message,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        if (!message.HasValidSignature(_options.HashSecret))
        {
            _logger.LogWarning(
                "Kết quả cổng thanh toán có chữ ký không hợp lệ: mã giao dịch {PaymentCode}, IP {ClientIp}",
                message.Code,
                clientIp);

            return ServiceResult<PaymentResultResponse>.Fail(StatusCodes.Status400BadRequest, "Chữ ký không hợp lệ.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        await _db.LockPaymentTransactionAsync(message.Code, cancellationToken);

        var payment = await _db.PaymentTransactions.FirstOrDefaultAsync(t => t.Code == message.Code, cancellationToken);

        if (payment is null)
        {
            return ServiceResult<PaymentResultResponse>.Fail(StatusCodes.Status404NotFound, TransactionNotFoundMessage);
        }

        if (!payment.IsPending)
        {
            return ServiceResult<PaymentResultResponse>.Ok(new PaymentResultResponse(payment.Code, payment.Status));
        }

        var now = DateTimeOffset.UtcNow;
        var gatewayTransactionNo = message.GatewayTransactionNo;

        if (!payment.ExpireIfDue(now, gatewayTransactionNo))
        {
            switch (Enum.Parse<PaymentGatewayResult>(message.Result))
            {
                case PaymentGatewayResult.ThatBai:
                    payment.Fail("Cổng thanh toán báo giao dịch không thành công.", gatewayTransactionNo, now);
                    break;

                case PaymentGatewayResult.Huy:
                    payment.CancelByGateway(gatewayTransactionNo, now);
                    break;

                case PaymentGatewayResult.ThanhCong when message.Amount != payment.Amount:
                    payment.Fail("Số tiền cổng báo về không khớp với giao dịch.", gatewayTransactionNo, now);
                    break;

                case PaymentGatewayResult.ThanhCong when payment.Purpose == PaymentTransactionPurpose.HoaDon:
                    await RecordInvoicePaymentAsync(payment, gatewayTransactionNo, now, cancellationToken);
                    break;

                case PaymentGatewayResult.ThanhCong:
                    await RecordDepositPaymentAsync(payment, gatewayTransactionNo, now, cancellationToken);
                    break;
            }
        }

        // Ghi nhận hóa đơn đổi dòng hóa đơn, ghi nhận cọc đổi dòng hợp đồng (xmin): Chủ trọ sửa hoặc hủy chính hóa đơn này,
        // hay xác nhận cọc tay, thu hồi, hủy chính hợp đồng này cùng lúc thì một bên nhận DbUpdateConcurrencyException,
        // ConcurrencyConflictExceptionHandler trả 409 và không có gì được lưu.
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ServiceResult<PaymentResultResponse>.Ok(new PaymentResultResponse(payment.Code, payment.Status));
    }

    /// <summary>
    /// FR-149: hóa đơn của hợp đồng người gọi đứng tên, người thuê đã được thấy; chờ trả tiền và còn phải trả. Khóa giao
    /// dịch đang chờ của hóa đơn, rồi khóa hóa đơn, trước khi đọc hóa đơn.
    /// </summary>
    private async Task<ServiceResult<Payable>> PrepareInvoicePaymentAsync(
        long tenantUserId,
        long invoiceId,
        CancellationToken cancellationToken)
    {
        var pending = await _db.LockPendingPaymentTransactionsOfInvoiceAsync(invoiceId, cancellationToken);
        await _db.LockInvoiceAsync(invoiceId, cancellationToken);

        var invoice = await _db.Invoices
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == invoiceId && i.Contract.TenantUserId == tenantUserId, cancellationToken);

        if (invoice is null || !invoice.IsVisibleToTenant)
        {
            return ServiceResult<Payable>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy hóa đơn.");
        }

        if (!invoice.CanPayViaGateway)
        {
            return ServiceResult<Payable>.Fail(
                StatusCodes.Status409Conflict,
                invoice.Status switch
                {
                    InvoiceStatus.ChoXacNhan => "Hóa đơn đang chờ Chủ trọ xác nhận lượt báo thanh toán.",
                    InvoiceStatus.DaThanhToan => "Hóa đơn đã thanh toán xong.",
                    InvoiceStatus.DaChuyenThanhLy =>
                        "Hóa đơn đã chuyển vào hóa đơn thanh lý. Thanh toán trên hóa đơn thanh lý.",
                    _ => "Chỉ thanh toán qua cổng được khi hóa đơn ở Chưa thanh toán, Thanh toán một phần hoặc Quá hạn " +
                         "và còn phải trả."
                });
        }

        return ServiceResult<Payable>.Ok(
            new Payable(PaymentTransactionPurpose.HoaDon, invoice.Id, invoice.RemainingAmount, pending));
    }

    /// <summary>
    /// FR-148: hợp đồng người gọi đứng tên, đang chờ nhận cọc, có tiền cọc và chưa quá hạn giữ chỗ 72 giờ — tự kiểm hạn,
    /// không chờ tác vụ định kỳ hủy hợp đồng.
    /// </summary>
    private async Task<ServiceResult<Payable>> PrepareDepositPaymentAsync(
        long tenantUserId,
        long contractId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var pending = await _db.LockPendingPaymentTransactionsOfContractAsync(contractId, cancellationToken);
        await _db.LockContractAsync(contractId, cancellationToken);

        var contract = await _db.Contracts
            .AsNoTracking()
            .Include(c => c.RentalRequest)
            .FirstOrDefaultAsync(c => c.Id == contractId && c.TenantUserId == tenantUserId, cancellationToken);

        if (contract is null)
        {
            return ServiceResult<Payable>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy hợp đồng.");
        }

        if (!contract.CanTransferDeposit(now))
        {
            return ServiceResult<Payable>.Fail(
                StatusCodes.Status409Conflict,
                "Chỉ trả tiền cọc qua cổng được khi hợp đồng đang chờ nhận cọc, có tiền cọc và chưa quá hạn giữ chỗ.");
        }

        return ServiceResult<Payable>.Ok(
            new Payable(PaymentTransactionPurpose.TienCoc, contract.Id, contract.DepositAmount, pending));
    }

    /// <summary>
    /// FR-150, FR-152: hóa đơn vẫn chờ trả đúng số tiền của giao dịch thì ghi một lượt Cổng thanh toán ở Đã xác nhận, hóa
    /// đơn sang Đã thanh toán; ghi nhật ký <c>GhiNhanThanhToanQuaCong</c> với người tạo giao dịch là người thực hiện, hai
    /// bên nhận thông báo <c>ThanhToanQuaCongThanhCong</c>. Ngược lại giao dịch Thất bại, không ghi nhận tiền.
    /// </summary>
    private async Task RecordInvoicePaymentAsync(
        PaymentTransaction payment,
        string gatewayTransactionNo,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        // Dòng giao dịch đã khóa ở ProcessGatewayResultAsync; khóa thêm hóa đơn theo đúng thứ tự của CreateAsync.
        await _db.LockInvoiceAsync(payment.InvoiceId!.Value, cancellationToken);

        var invoice = await _db.Invoices
            .Include(i => i.Contract)
            .ThenInclude(c => c.Room)
            .ThenInclude(r => r.Property)
            .FirstAsync(i => i.Id == payment.InvoiceId, cancellationToken);

        if (!invoice.CanRecordGatewayPayment(payment.Amount))
        {
            payment.Fail("Hóa đơn không còn chờ thanh toán số tiền này.", gatewayTransactionNo, now);
            return;
        }

        var before = new { Status = invoice.Status.ToString(), invoice.PaidAmount };

        invoice.RecordGatewayPayment(payment, now);
        payment.Succeed(gatewayTransactionNo, now);

        _auditLogger.Write(
            payment.PayerUserId,
            "GhiNhanThanhToanQuaCong",
            nameof(Invoice),
            invoice.Id,
            before,
            new
            {
                PaymentCode = payment.Code,
                payment.Amount,
                invoice.PaidAmount,
                Status = invoice.Status.ToString()
            });

        var contract = invoice.Contract;
        var room = ContractService.RoomLabel(contract);
        var label = InvoiceLabel(invoice, sentenceStart: false);

        _notifier.Notify(
            contract.TenantUserId,
            "ThanhToanQuaCongThanhCong",
            "Thanh toán qua cổng thành công",
            $"Bạn đã thanh toán {Money(payment.Amount)} cho {label} phòng {room} qua cổng thanh toán " +
            $"(mã giao dịch {payment.Code}). Hóa đơn đã thanh toán xong.",
            nameof(Invoice),
            invoice.Id);

        _notifier.Notify(
            contract.Room.Property.LandlordUserId,
            "ThanhToanQuaCongThanhCong",
            "Người thuê thanh toán qua cổng",
            $"Người thuê phòng {room} đã thanh toán {Money(payment.Amount)} cho {label} qua cổng thanh toán " +
            $"(mã giao dịch {payment.Code}). Hóa đơn đã thanh toán xong.",
            nameof(Invoice),
            invoice.Id);
    }

    /// <summary>
    /// FR-148, FR-152: hợp đồng vẫn chờ nhận cọc, còn hạn giữ chỗ và tiền cọc bằng số tiền giao dịch thì ghi nhận cọc —
    /// thời điểm nhận là lúc ghi nhận, hình thức Cổng thanh toán — hợp đồng sang Đang hiệu lực, phòng sang Đang thuê như khi
    /// Chủ trọ xác nhận cọc; ghi nhật ký <c>GhiNhanCocQuaCong</c> với người tạo giao dịch là người thực hiện, hai bên nhận
    /// <c>CocQuaCongThanhCong</c> và <c>HopDongCoHieuLuc</c>. Ngược lại giao dịch Thất bại, không ghi nhận tiền.
    /// </summary>
    private async Task RecordDepositPaymentAsync(
        PaymentTransaction payment,
        string gatewayTransactionNo,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await _db.LockContractAsync(payment.ContractId!.Value, cancellationToken);

        var contract = await _db.Contracts
            .Include(c => c.RentalRequest)
            .Include(c => c.Room)
            .ThenInclude(r => r.Property)
            .FirstAsync(c => c.Id == payment.ContractId, cancellationToken);

        if (!contract.CanRecordGatewayDeposit(payment.Amount, now))
        {
            payment.Fail("Hợp đồng không còn chờ nhận cọc.", gatewayTransactionNo, now);
            return;
        }

        var previousStatus = contract.Status;

        contract.RecordGatewayDeposit(payment, now);
        payment.Succeed(gatewayTransactionNo, now);

        // BR-23
        _auditLogger.Write(
            payment.PayerUserId,
            "GhiNhanCocQuaCong",
            nameof(Contract),
            contract.Id,
            new { Status = previousStatus.ToString() },
            new
            {
                PaymentCode = payment.Code,
                payment.Amount,
                contract.DepositReceivedAt,
                Status = contract.Status.ToString()
            });

        var room = ContractService.RoomLabel(contract);

        _notifier.Notify(
            contract.TenantUserId,
            "CocQuaCongThanhCong",
            "Trả tiền cọc qua cổng thành công",
            $"Bạn đã trả tiền cọc {Money(payment.Amount)} cho hợp đồng thuê phòng {room} qua cổng thanh toán " +
            $"(mã giao dịch {payment.Code}).",
            nameof(Contract),
            contract.Id);

        _notifier.Notify(
            contract.Room.Property.LandlordUserId,
            "CocQuaCongThanhCong",
            "Người thuê trả tiền cọc qua cổng",
            $"Người thuê phòng {room} đã trả tiền cọc {Money(payment.Amount)} qua cổng thanh toán " +
            $"(mã giao dịch {payment.Code}). Hệ thống đã ghi nhận cọc, bạn không cần xác nhận.",
            nameof(Contract),
            contract.Id);

        ContractService.OnActivated(contract, _notifier);
    }

    /// <summary>
    /// Giao dịch của người gọi; còn ChoThanhToan mà đã quá hạn thì chuyển Hết hạn trước khi trả về (FR-151). Không phải của
    /// người gọi thì <c>null</c>.
    /// </summary>
    private async Task<PaymentTransaction?> FindOwnedAsync(
        long tenantUserId,
        string code,
        CancellationToken cancellationToken)
    {
        var found = await _db.PaymentTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code == code && t.PayerUserId == tenantUserId, cancellationToken);

        return found is not null && found.IsPending && found.IsExpired(DateTimeOffset.UtcNow)
            ? await ExpireAsync(code, cancellationToken)
            : found;
    }

    /// <summary>
    /// Chuyển Hết hạn dưới khóa dòng: kết quả của cổng đến cùng lúc thì một trong hai chờ bên kia xong rồi đọc trạng thái
    /// mới, không ghi đè lên nhau.
    /// </summary>
    private async Task<PaymentTransaction> ExpireAsync(string code, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        await _db.LockPaymentTransactionAsync(code, cancellationToken);

        var payment = await _db.PaymentTransactions.FirstAsync(t => t.Code == code, cancellationToken);

        if (payment.ExpireIfDue(DateTimeOffset.UtcNow))
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return payment;
    }

    /// <summary>
    /// Mô tả khoản trên trang cổng (api-design mục 9.2): hóa đơn ghi kỳ, phòng, khu trọ; tiền cọc ghi
    /// "Tiền cọc hợp đồng phòng …".
    /// </summary>
    private async Task<string> DescribeAsync(PaymentTransaction payment, CancellationToken cancellationToken)
    {
        if (payment.Purpose == PaymentTransactionPurpose.HoaDon)
        {
            var invoice = await _db.Invoices
                .AsNoTracking()
                .Include(i => i.Contract)
                .ThenInclude(c => c.Room)
                .ThenInclude(r => r.Property)
                .FirstAsync(i => i.Id == payment.InvoiceId, cancellationToken);

            return $"{InvoiceLabel(invoice, sentenceStart: true)}, phòng {RoomAndProperty(invoice.Contract)}";
        }

        var contract = await _db.Contracts
            .AsNoTracking()
            .Include(c => c.Room)
            .ThenInclude(r => r.Property)
            .FirstAsync(c => c.Id == payment.ContractId, cancellationToken);

        return $"Tiền cọc hợp đồng phòng {RoomAndProperty(contract)}";
    }

    private static PaymentTransactionResponse ResponseOf(PaymentTransaction payment)
        => new(
            payment.Code,
            payment.Purpose,
            payment.InvoiceId,
            payment.ContractId,
            payment.Amount,
            payment.Status,
            payment.CreatedAt,
            payment.ExpiresAt,
            payment.CompletedAt,
            payment.FailureReason,
            $"/mock-gateway/{payment.Code}");

    private static string RoomAndProperty(Contract contract) => $"{contract.Room.Code}, {contract.Room.Property.Name}";

    /// <summary>Tên hóa đơn: hóa đơn thanh lý không gọi theo kỳ, như trong thông báo của hóa đơn.</summary>
    private static string InvoiceLabel(Invoice invoice, bool sentenceStart)
    {
        var label = invoice.Type == InvoiceType.ThanhLy
            ? "hóa đơn thanh lý"
            : $"hóa đơn kỳ {invoice.PeriodStart:dd/MM/yyyy} – {invoice.PeriodEnd:dd/MM/yyyy}";

        return sentenceStart ? "H" + label[1..] : label;
    }

    /// <summary>Số tiền kiểu Việt Nam, dấu chấm ngăn hàng nghìn: 2.350.000 đồng.</summary>
    private static string Money(decimal amount)
        => amount.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", ".") + " đồng";

    /// <summary>Khoản cần trả đã qua kiểm tra quyền và trạng thái, cùng số tiền server tính.</summary>
    /// <param name="Pending">Giao dịch đang chờ của khoản, đã khóa dòng và được theo dõi — sẽ bị hủy khi tạo giao dịch mới.</param>
    private sealed record Payable(
        PaymentTransactionPurpose Purpose,
        long TargetId,
        decimal Amount,
        List<PaymentTransaction> Pending);
}
