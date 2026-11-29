import { useQueryClient } from '@tanstack/react-query'
import { Ban, CircleCheck, CircleX, Clock, TimerOff, type LucideIcon } from 'lucide-react'
import { useEffect, useRef } from 'react'
import { Link, useParams } from 'react-router'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import { Fact, FactList } from '@/components/FactList'
import MoneyText from '@/components/MoneyText'
import PageHeader from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { contractsQueryKey } from '@/hooks/useContractList'
import { invoicesQueryKey } from '@/hooks/useInvoice'
import { notificationsQueryKey } from '@/hooks/useNotificationList'
import { usePayment } from '@/hooks/usePayment'
import { tenantDashboardQueryKey } from '@/hooks/useTenantDashboard'
import { isNotFoundError } from '@/lib/apiError'
import { cn } from '@/lib/utils'
import NotFoundPage from '@/pages/public/NotFoundPage'
import type { PaymentTransaction, PaymentTransactionStatus } from '@/types/paymentTypes'
import { formatDateTime } from '@/utils/formatDateTime'
import { getPaymentReturnLink } from '@/utils/getPaymentReturnLink'

interface ResultDisplay {
  title: string
  icon: LucideIcon
  /** Màu biểu tượng theo tông trạng thái (docs/design-system.md mục 7). */
  iconClassName: string
}

const RESULT_DISPLAYS: Record<PaymentTransactionStatus, ResultDisplay> = {
  ThanhCong: { title: 'Thanh toán thành công', icon: CircleCheck, iconClassName: 'text-success' },
  ThatBai: { title: 'Thanh toán không thành công', icon: CircleX, iconClassName: 'text-destructive' },
  DaHuy: { title: 'Đã hủy giao dịch', icon: Ban, iconClassName: 'text-muted-foreground' },
  HetHan: { title: 'Giao dịch đã hết hạn', icon: TimerOff, iconClassName: 'text-muted-foreground' },
  ChoThanhToan: { title: 'Giao dịch đang chờ thanh toán', icon: Clock, iconClassName: 'text-warning' },
}

const PURPOSE_LABELS: Record<PaymentTransaction['purpose'], string> = {
  HoaDon: 'Hóa đơn',
  TienCoc: 'Tiền cọc',
}

/**
 * T12 — Kết quả thanh toán qua cổng (docs/frontend-screens.md mục 5). Hiện theo `status` server trả; luôn có nút
 * quay về khoản vừa trả. Thành công thì làm mới hóa đơn hoặc hợp đồng, dashboard, số đếm menu (lấy từ dashboard) và
 * thông báo, vì server vừa ghi nhận tiền và gửi thông báo trong cùng transaction.
 */
export default function PaymentResultPage() {
  const { code = '' } = useParams()
  // Giao dịch không phải của mình hoặc mã sai thì server trả 404.
  const paymentQuery = usePayment(code)

  if (isNotFoundError(paymentQuery.error)) {
    return <NotFoundPage />
  }

  return (
    <section className="flex flex-col gap-6">
      {paymentQuery.isPending ? (
        <PaymentResultSkeleton />
      ) : paymentQuery.isLoadingError ? (
        <ApiErrorAlert error={paymentQuery.error} onRetry={() => void paymentQuery.refetch()} />
      ) : (
        <PaymentResultContent payment={paymentQuery.data} />
      )}
    </section>
  )
}

function PaymentResultContent({ payment }: { payment: PaymentTransaction }) {
  useRefreshAfterSuccess(payment)
  const display = RESULT_DISPLAYS[payment.status]
  const Icon = display.icon
  const returnLink = getPaymentReturnLink(payment)

  return (
    <>
      <PageHeader title="Kết quả thanh toán" />

      <div className="flex flex-col gap-5 rounded-xl border bg-card p-5 text-card-foreground md:p-6">
        <div className="flex items-start gap-3">
          <Icon className={cn('size-8 shrink-0', display.iconClassName)} aria-hidden="true" />
          <div className="flex min-w-0 flex-col gap-1">
            <h2 className="text-xl font-bold wrap-anywhere">{display.title}</h2>
            <ResultMessage payment={payment} />
          </div>
        </div>

        <FactList>
          <Fact label="Khoản thanh toán">{PURPOSE_LABELS[payment.purpose]}</Fact>
          <Fact label="Số tiền">
            <MoneyText amount={payment.amount} />
          </Fact>
          <Fact label="Mã giao dịch">
            <span className="font-mono">{payment.code}</span>
          </Fact>
          {payment.completedAt && (
            <Fact label={payment.status === 'ThanhCong' ? 'Thời điểm ghi nhận' : 'Thời điểm kết thúc'}>
              {formatDateTime(payment.completedAt)}
            </Fact>
          )}
        </FactList>

        <div className="flex flex-col gap-2 md:flex-row">
          {returnLink && (
            <Button asChild size="page">
              <Link to={returnLink.to}>{returnLink.label}</Link>
            </Button>
          )}
          {payment.status === 'ChoThanhToan' && (
            <Button asChild size="page" variant="outline">
              <Link to={payment.paymentUrl}>Quay lại cổng thanh toán</Link>
            </Button>
          )}
        </div>
      </div>
    </>
  )
}

function ResultMessage({ payment }: { payment: PaymentTransaction }) {
  const retryHint =
    payment.purpose === 'HoaDon'
      ? 'Mở lại hóa đơn và bấm Thanh toán qua cổng để tạo giao dịch mới.'
      : 'Mở lại hợp đồng và bấm Thanh toán qua cổng để tạo giao dịch mới.'

  switch (payment.status) {
    case 'ThanhCong':
      return (
        <p className="text-sm text-muted-foreground">
          Hệ thống đã ghi nhận <MoneyText amount={payment.amount} className="font-medium text-foreground" />
          {payment.purpose === 'HoaDon'
            ? '; hóa đơn đã thanh toán đủ, không cần chờ Chủ trọ xác nhận.'
            : '; hợp đồng đã có hiệu lực, không cần chờ Chủ trọ xác nhận.'}
        </p>
      )
    case 'ThatBai':
      return (
        <p className="text-sm text-muted-foreground wrap-anywhere">
          {payment.failureReason ?? 'Cổng thanh toán báo giao dịch không thành công.'} Chưa có tiền nào được ghi nhận.{' '}
          {retryHint}
        </p>
      )
    case 'DaHuy':
    case 'HetHan':
      return <p className="text-sm text-muted-foreground">Chưa có tiền nào được ghi nhận. {retryHint}</p>
    case 'ChoThanhToan':
      return (
        <p className="text-sm text-muted-foreground">
          Bạn chưa chọn kết quả trên cổng thanh toán. Quay lại cổng để hoàn tất trước khi giao dịch hết hạn.
        </p>
      )
  }
}

/**
 * Giao dịch thành công thì server đã đổi hóa đơn (hoặc hợp đồng và phòng), dashboard và gửi thông báo. Làm mới các
 * khóa đó một lần cho mỗi mã giao dịch, để T4, T5, T1 và số đếm menu không hiện trạng thái cũ còn trong cache.
 */
function useRefreshAfterSuccess(payment: PaymentTransaction) {
  const queryClient = useQueryClient()
  const refreshedCode = useRef<string | null>(null)

  useEffect(() => {
    if (payment.status !== 'ThanhCong' || refreshedCode.current === payment.code) {
      return
    }
    refreshedCode.current = payment.code
    for (const queryKey of [invoicesQueryKey, contractsQueryKey, tenantDashboardQueryKey, notificationsQueryKey]) {
      void queryClient.invalidateQueries({ queryKey })
    }
  }, [payment.code, payment.status, queryClient])
}

function PaymentResultSkeleton() {
  return (
    <div className="flex flex-col gap-6" aria-busy="true">
      <Skeleton className="h-8 w-56 max-w-full" />
      <Skeleton className="h-56 w-full" />
    </div>
  )
}
