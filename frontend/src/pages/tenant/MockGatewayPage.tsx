import { CircleCheck, CircleX, FlaskConical, Landmark, Undo2 } from 'lucide-react'
import { useEffect, useState, type ReactNode } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import MoneyText from '@/components/MoneyText'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Spinner } from '@/components/ui/spinner'
import { useCompleteMockGatewaySession } from '@/hooks/useCompleteMockGatewaySession'
import { useMockGatewaySession } from '@/hooks/useMockGatewaySession'
import { getApiErrorInfo, isNotFoundError } from '@/lib/apiError'
import { cn } from '@/lib/utils'
import NotFoundPage from '@/pages/public/NotFoundPage'
import type { MockGatewayResult, MockGatewaySession } from '@/types/paymentTypes'
import { getGatewayCountdown } from '@/utils/getGatewayCountdown'

// Đếm ngược tính bằng giây nên vẽ lại mỗi giây.
const TICK_MS = 1000

const RESULT_BUTTONS: { result: MockGatewayResult; label: string; icon: ReactNode; className: string }[] = [
  {
    result: 'ThanhCong',
    label: 'Thanh toán thành công',
    icon: <CircleCheck />,
    className: 'bg-indigo-700 text-white hover:bg-indigo-800',
  },
  {
    result: 'ThatBai',
    label: 'Thanh toán thất bại',
    icon: <CircleX />,
    className: 'border border-rose-300 bg-white text-rose-700 hover:bg-rose-50',
  },
  {
    result: 'Huy',
    label: 'Hủy',
    icon: <Undo2 />,
    className: 'bg-transparent text-slate-600 hover:bg-slate-200',
  },
]

/**
 * T11 — Cổng thanh toán giả lập (docs/frontend-screens.md mục 5, docs/api-design.md mục 9.2). Không dùng
 * `TenantLayout`: trang đóng vai cổng của bên thứ ba nên dùng màu, chữ và khung riêng, không có menu SmartRent.
 * Người thuê chọn một trong ba kết quả; trang gọi `/complete` rồi chuyển sang T12, kể cả khi server trả `409`
 * (giao dịch vừa kết thúc hoặc hết hạn) — T12 đọc trạng thái thật.
 */
export default function MockGatewayPage() {
  const { code = '' } = useParams()
  // Giao dịch không phải của mình, mã sai, hoặc cổng đang tắt thì server trả 404.
  const sessionQuery = useMockGatewaySession(code)

  if (isNotFoundError(sessionQuery.error)) {
    return (
      <div className="min-h-svh px-4">
        <NotFoundPage />
      </div>
    )
  }

  return (
    <GatewayShell>
      {sessionQuery.isPending ? (
        <GatewaySkeleton />
      ) : sessionQuery.isLoadingError ? (
        <ApiErrorAlert error={sessionQuery.error} onRetry={() => void sessionQuery.refetch()} />
      ) : (
        <GatewayCheckout session={sessionQuery.data} />
      )}
    </GatewayShell>
  )
}

/** Khung trang cổng: dải cảnh báo giả lập, thanh tên cổng, thẻ thanh toán ở giữa. Chữ hệ thống, nền xám xanh. */
function GatewayShell({ children }: { children: ReactNode }) {
  return (
    <div className="flex min-h-svh flex-col bg-slate-100 font-[system-ui,sans-serif] text-slate-900">
      <p
        role="note"
        className="flex items-center justify-center gap-2 bg-amber-300 px-4 py-2 text-center text-sm font-semibold text-amber-950"
      >
        <FlaskConical className="size-4 shrink-0" aria-hidden="true" />
        Cổng thanh toán giả lập — không trừ tiền thật
      </p>
      <header className="bg-indigo-900 text-white">
        <div className="mx-auto flex max-w-md items-center gap-2 px-4 py-3">
          <Landmark className="size-5" aria-hidden="true" />
          <span className="font-semibold tracking-wide">Cổng thanh toán</span>
          <span className="ml-auto rounded-sm bg-white/15 px-2 py-0.5 text-xs">Môi trường thử</span>
        </div>
      </header>
      <main className="mx-auto flex w-full max-w-md flex-1 flex-col gap-4 px-4 py-6">{children}</main>
      <footer className="mx-auto w-full max-w-md px-4 pb-6 text-xs text-slate-500">
        Trang này mô phỏng cổng thanh toán của bên thứ ba để thử luồng trả tiền. Không có tiền nào được chuyển; kết
        quả bạn chọn được gửi về SmartRent kèm chữ ký như một cổng thật.
      </footer>
    </div>
  )
}

function GatewayCheckout({ session }: { session: MockGatewaySession }) {
  const navigate = useNavigate()
  const mutation = useCompleteMockGatewaySession(session.code)
  const [pendingResult, setPendingResult] = useState<MockGatewayResult | null>(null)
  const [now, setNow] = useState(() => new Date())
  const isWaiting = session.status === 'ChoThanhToan'
  const countdown = getGatewayCountdown(session.expiresAt, now)
  // Đồng hồ máy người dùng chỉ để ẩn nút sớm; server vẫn tự kiểm hạn khi nhận `/complete`.
  const isOpen = isWaiting && !countdown.isExpired

  // Chỉ đếm khi còn chọn được kết quả; hết hạn hoặc đã có kết quả thì dừng.
  useEffect(() => {
    if (!isOpen) {
      return
    }
    const timer = setInterval(() => setNow(new Date()), TICK_MS)
    return () => clearInterval(timer)
  }, [isOpen])
  const resultPath = `/tenant/payments/${encodeURIComponent(session.code)}`
  // `409` cũng chuyển sang T12 nên không hiện ở đây; chỉ lỗi mạng, 5xx, 429 giữ người thuê lại trang cổng.
  const shownError = mutation.error && getApiErrorInfo(mutation.error).status !== 409 ? mutation.error : null

  function choose(result: MockGatewayResult) {
    setPendingResult(result)
    mutation.mutate(result, {
      // `replace`: bấm quay lại ở T12 không mở lại trang cổng của giao dịch đã kết thúc.
      onSuccess: () => void navigate(resultPath, { replace: true }),
      onError: (error) => {
        if (getApiErrorInfo(error).status === 409) {
          void navigate(resultPath, { replace: true })
        }
      },
      onSettled: () => setPendingResult(null),
    })
  }

  return (
    <section aria-labelledby="gateway-amount" className="flex flex-col gap-5 rounded-lg bg-white p-5 shadow-sm">
      <div className="flex flex-col gap-1">
        <p className="text-xs font-medium tracking-wider text-slate-500 uppercase">Đơn vị nhận tiền</p>
        <p className="text-lg font-semibold wrap-anywhere">{session.merchantName}</p>
        <p className="text-sm text-slate-600 wrap-anywhere">{session.description}</p>
      </div>

      <div className="flex flex-col gap-1 border-y border-slate-200 py-4">
        <p id="gateway-amount" className="text-sm text-slate-500">
          Số tiền thanh toán
        </p>
        <MoneyText amount={session.amount} className="text-3xl font-bold text-indigo-900" />
      </div>

      <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 text-sm">
        <dt className="text-slate-500">Mã giao dịch</dt>
        <dd className="font-mono font-medium wrap-anywhere">{session.code}</dd>
        {isWaiting && (
          <>
            <dt className="text-slate-500">Hết hạn sau</dt>
            <dd>
              <time
                dateTime={session.expiresAt}
                className={countdown.isExpired ? 'font-medium text-rose-700' : 'font-medium tabular-nums'}
              >
                {countdown.isExpired ? 'Đã hết hạn' : countdown.text}
              </time>
            </dd>
          </>
        )}
      </dl>

      {isOpen ? (
        <div className="flex flex-col gap-3">
          <p className="text-sm text-slate-600">Chọn kết quả để mô phỏng phản hồi của ngân hàng.</p>
          <ApiErrorAlert error={shownError} />
          {RESULT_BUTTONS.map((button) => (
            <Button
              key={button.result}
              type="button"
              size="lg"
              className={cn('w-full', button.className)}
              disabled={mutation.isPending}
              onClick={() => choose(button.result)}
            >
              {pendingResult === button.result ? <Spinner /> : button.icon}
              {button.label}
            </Button>
          ))}
        </div>
      ) : (
        <div className="flex flex-col gap-3 rounded-md bg-slate-100 p-4">
          <p className="font-semibold">Giao dịch đã kết thúc</p>
          <p className="text-sm text-slate-600">
            {isWaiting
              ? 'Đã quá thời gian thanh toán của giao dịch này. Xem kết quả để tạo giao dịch mới.'
              : 'Giao dịch này đã có kết quả, không chọn lại được.'}
          </p>
          <Button asChild size="lg" className="w-full bg-indigo-700 text-white hover:bg-indigo-800">
            <Link to={resultPath} replace>
              Xem kết quả
            </Link>
          </Button>
        </div>
      )}
    </section>
  )
}

function GatewaySkeleton() {
  return (
    <div className="flex flex-col gap-5 rounded-lg bg-white p-5 shadow-sm" aria-busy="true">
      <Skeleton className="h-6 w-40" />
      <Skeleton className="h-4 w-full" />
      <Skeleton className="h-10 w-48" />
      <Skeleton className="h-11 w-full" />
      <Skeleton className="h-11 w-full" />
    </div>
  )
}
