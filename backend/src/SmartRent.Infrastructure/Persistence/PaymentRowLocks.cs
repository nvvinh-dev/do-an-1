using Microsoft.EntityFrameworkCore;
using SmartRent.Domain.Entities;

namespace SmartRent.Infrastructure.Persistence;

/// <summary>
/// Khóa dòng cho thanh toán qua cổng (<c>SELECT … FOR UPDATE</c>). Bảng <c>payment_transactions</c> không có concurrency
/// token: nhận kết quả, tạo giao dịch mới cho cùng khoản (hủy giao dịch cũ) và chuyển Hết hạn khi xem đều khóa dòng trước
/// khi nạp, nên thao tác chạy sau chờ thao tác trước xong và đọc trạng thái mới — một giao dịch vừa ghi nhận tiền không bị
/// ghi đè thành Đã hủy (FR-153, security-design mục 9 điều 20). Thứ tự khóa luôn là dòng giao dịch trước, rồi tới dòng hóa
/// đơn hoặc hợp đồng, để tạo giao dịch và nhận kết quả không khóa chéo nhau. Cách dùng như <see cref="PropertyRowLocks"/>:
/// gọi khi đã mở transaction.
/// </summary>
public static class PaymentRowLocks
{
    /// <summary>Nhận kết quả của cổng hoặc chuyển Hết hạn một giao dịch.</summary>
    public static Task LockPaymentTransactionAsync(this AppDbContext db, string code, CancellationToken cancellationToken)
        => db.ExecuteLockAsync($"SELECT 1 FROM payment_transactions WHERE code = {code} FOR UPDATE", cancellationToken);

    /// <summary>
    /// Khóa và nạp (có theo dõi) giao dịch đang chờ của một hóa đơn, trước khi hủy để tạo giao dịch mới. Khóa và đọc là
    /// cùng một câu lệnh, nên giao dịch được hủy đúng là giao dịch đang bị khóa: giao dịch vừa nhận kết quả xong trong lúc
    /// chờ khóa không còn ChoThanhToan và không có trong danh sách.
    /// </summary>
    public static Task<List<PaymentTransaction>> LockPendingPaymentTransactionsOfInvoiceAsync(
        this AppDbContext db,
        long invoiceId,
        CancellationToken cancellationToken)
        => db.QueryLockedAsync(
            db.PaymentTransactions.FromSql(
                $"SELECT * FROM payment_transactions WHERE invoice_id = {invoiceId} AND status = 'ChoThanhToan' FOR UPDATE"),
            cancellationToken);

    /// <summary>Như <see cref="LockPendingPaymentTransactionsOfInvoiceAsync"/>, cho giao dịch tiền cọc của một hợp đồng.</summary>
    public static Task<List<PaymentTransaction>> LockPendingPaymentTransactionsOfContractAsync(
        this AppDbContext db,
        long contractId,
        CancellationToken cancellationToken)
        => db.QueryLockedAsync(
            db.PaymentTransactions.FromSql(
                $"SELECT * FROM payment_transactions WHERE contract_id = {contractId} AND status = 'ChoThanhToan' FOR UPDATE"),
            cancellationToken);

    /// <summary>
    /// Hóa đơn sắp được tạo giao dịch hoặc ghi nhận tiền qua cổng. Gọi sau khi đã khóa dòng giao dịch, trước khi đọc hóa
    /// đơn.
    /// </summary>
    public static Task LockInvoiceAsync(this AppDbContext db, long invoiceId, CancellationToken cancellationToken)
        => db.ExecuteLockAsync($"SELECT 1 FROM invoices WHERE id = {invoiceId} FOR UPDATE", cancellationToken);

    /// <summary>Hợp đồng sắp được tạo giao dịch tiền cọc hoặc ghi nhận cọc qua cổng. Thứ tự như <see cref="LockInvoiceAsync"/>.</summary>
    public static Task LockContractAsync(this AppDbContext db, long contractId, CancellationToken cancellationToken)
        => db.ExecuteLockAsync($"SELECT 1 FROM contracts WHERE id = {contractId} FOR UPDATE", cancellationToken);

    private static Task<List<T>> QueryLockedAsync<T>(
        this AppDbContext db,
        IQueryable<T> query,
        CancellationToken cancellationToken)
    {
        // Ngoài transaction, khóa nhả ngay khi câu lệnh chạy xong nên không có tác dụng.
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Khóa dòng phải chạy trong transaction đã mở.");
        }

        return query.ToListAsync(cancellationToken);
    }
}
