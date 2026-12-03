namespace SmartRent.Infrastructure.Persistence;

/// <summary>
/// Khóa dòng giao dịch qua cổng thanh toán (<c>SELECT … FOR UPDATE</c>). Bảng <c>payment_transactions</c> không có
/// concurrency token: nhận kết quả, tạo giao dịch mới cho cùng khoản (hủy giao dịch cũ) và chuyển Hết hạn khi xem đều
/// khóa dòng trước khi nạp, nên thao tác chạy sau chờ thao tác trước xong và đọc trạng thái mới — một giao dịch vừa ghi
/// nhận tiền không bị ghi đè thành Đã hủy (FR-153, security-design mục 9 điều 20). Cách dùng như
/// <see cref="PropertyRowLocks"/>: gọi khi đã mở transaction, trước khi nạp entity.
/// </summary>
public static class PaymentRowLocks
{
    /// <summary>Nhận kết quả của cổng hoặc chuyển Hết hạn một giao dịch.</summary>
    public static Task LockPaymentTransactionAsync(this AppDbContext db, string code, CancellationToken cancellationToken)
        => db.ExecuteLockAsync($"SELECT 1 FROM payment_transactions WHERE code = {code} FOR UPDATE", cancellationToken);

    /// <summary>Giao dịch đang chờ của một hóa đơn, trước khi hủy nó để tạo giao dịch mới.</summary>
    public static Task LockPendingPaymentTransactionsOfInvoiceAsync(
        this AppDbContext db,
        long invoiceId,
        CancellationToken cancellationToken)
        => db.ExecuteLockAsync(
            $"SELECT 1 FROM payment_transactions WHERE invoice_id = {invoiceId} AND status = 'ChoThanhToan' FOR UPDATE",
            cancellationToken);

    /// <summary>Giao dịch tiền cọc đang chờ của một hợp đồng, trước khi hủy nó để tạo giao dịch mới.</summary>
    public static Task LockPendingPaymentTransactionsOfContractAsync(
        this AppDbContext db,
        long contractId,
        CancellationToken cancellationToken)
        => db.ExecuteLockAsync(
            $"SELECT 1 FROM payment_transactions WHERE contract_id = {contractId} AND status = 'ChoThanhToan' FOR UPDATE",
            cancellationToken);
}
