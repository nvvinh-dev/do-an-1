import type { ReactNode } from 'react'
import MoneyText from '@/components/MoneyText'
import PrivatePhotoLink from '@/components/PrivatePhotoLink'
import StatusBadge from '@/components/StatusBadge'
import { Badge } from '@/components/ui/badge'
import type { PaymentReport } from '@/types/invoiceTypes'
import { formatDateTime } from '@/utils/formatDateTime'

interface PaymentReportListProps {
  reports: PaymentReport[]
  /** Nút cho lượt báo đang chờ (L8: Xác nhận, Từ chối); không truyền thì chỉ xem (T5). */
  renderPendingActions?: (report: PaymentReport) => ReactNode
}

/**
 * Lịch sử các lượt thanh toán của hóa đơn, dùng chung cho T5 và L8 (FR-45–FR-48), lượt mới trước. Lượt người thuê
 * tự báo có số tiền khai, ảnh minh chứng và kết quả — số tiền Chủ trọ xác nhận đã thu, hoặc lý do từ chối. Lượt trả
 * qua cổng (`source = CongThanhToan`) có nhãn "Qua cổng" kèm mã giao dịch, không có ảnh minh chứng và không có nút
 * xác nhận, từ chối vì hệ thống đã ghi nhận (BR-29, docs/frontend-screens.md T5, L8).
 */
export default function PaymentReportList({ reports, renderPendingActions }: PaymentReportListProps) {
  const sorted = [...reports].sort((a, b) => b.reportedAt.localeCompare(a.reportedAt))

  return (
    <div className="flex flex-col gap-4 rounded-xl border bg-card p-4 text-card-foreground shadow-sm md:p-6">
      <h2 className="text-lg font-bold">Lịch sử báo thanh toán</h2>
      {sorted.length === 0 ? (
        <p className="text-sm text-muted-foreground">Chưa có lượt báo thanh toán nào.</p>
      ) : (
        <ul className="flex flex-col divide-y">
          {sorted.map((report) => (
            <li key={report.id} className="flex flex-col gap-2 py-3 text-sm">
              {report.source === 'CongThanhToan' ? (
                <GatewayPaymentItem report={report} />
              ) : (
                <ManualReportItem report={report} renderPendingActions={renderPendingActions} />
              )}
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

/** Lượt trả qua cổng thanh toán giả lập: đã ở `DaXacNhan` từ lúc hệ thống ghi nhận. */
function GatewayPaymentItem({ report }: { report: PaymentReport }) {
  return (
    <>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <span className="text-muted-foreground">Trả lúc {formatDateTime(report.reportedAt)}</span>
        <div className="flex flex-wrap items-center gap-2">
          <Badge variant="secondary">Qua cổng</Badge>
          <StatusBadge kind="paymentReport" status={report.status} />
        </div>
      </div>
      <span>
        Số tiền đã trả: <MoneyText amount={report.reportedAmount} className="font-medium" />
      </span>
      {report.paymentCode && (
        <span>
          Mã giao dịch: <span className="font-mono font-medium wrap-anywhere">{report.paymentCode}</span>
        </span>
      )}
      <span className="text-muted-foreground">Hệ thống tự ghi nhận, không cần Chủ trọ xác nhận.</span>
    </>
  )
}

interface ManualReportItemProps {
  report: PaymentReport
  renderPendingActions?: (report: PaymentReport) => ReactNode
}

/** Lượt người thuê tự báo kèm ảnh minh chứng, chờ Chủ trọ đối chiếu. */
function ManualReportItem({ report, renderPendingActions }: ManualReportItemProps) {
  return (
    <>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <span className="text-muted-foreground">Báo lúc {formatDateTime(report.reportedAt)}</span>
        <StatusBadge kind="paymentReport" status={report.status} />
      </div>
      <span>
        Số tiền báo đã trả: <MoneyText amount={report.reportedAmount} className="font-medium" />
      </span>
      <PrivatePhotoLink url={report.proofImageUrl} label="Xem ảnh minh chứng" />
      {report.status === 'DaXacNhan' && report.confirmedAmount !== null && (
        <span>
          Đã xác nhận thu <MoneyText amount={report.confirmedAmount} className="font-medium" />
          {report.confirmedAt && ` lúc ${formatDateTime(report.confirmedAt)}`}
        </span>
      )}
      {report.status === 'TuChoiXacNhan' && report.rejectReason && (
        <span className="whitespace-pre-line wrap-anywhere">Lý do từ chối: {report.rejectReason}</span>
      )}
      {report.status === 'ChoXacNhan' && renderPendingActions?.(report)}
    </>
  )
}
