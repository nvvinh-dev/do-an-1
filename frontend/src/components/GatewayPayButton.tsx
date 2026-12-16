import { CreditCard } from 'lucide-react'
import { useNavigate } from 'react-router'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import MoneyText from '@/components/MoneyText'
import { Button } from '@/components/ui/button'
import { useCreatePayment } from '@/hooks/useCreatePayment'
import { cn } from '@/lib/utils'
import type { CreatePaymentRequest } from '@/types/paymentTypes'

interface GatewayPayButtonProps {
  /** Khoản cần trả: `{ contractId }` cho tiền cọc (T4), `{ invoiceId }` cho hóa đơn (T5). */
  request: CreatePaymentRequest
  /** Số tiền server trả trong chi tiết — tiền cọc, hoặc phần còn phải trả của hóa đơn — chỉ để hiển thị. */
  amount: number
  /** `gatewayPaymentAvailable` của chi tiết, cộng điều kiện trang tự kiểm (chưa quá hạn giữ chỗ). */
  available: boolean
  className?: string
}

/**
 * Khối **Thanh toán qua cổng** dùng chung cho T4 và T5 (docs/frontend-screens.md, mục "Thanh toán qua cổng"). Bấm thì
 * gọi `POST /payments` — server tự tính số tiền — rồi chuyển sang trang cổng giả lập (T11) theo `paymentUrl`.
 *
 * `409` thì trang tải lại và `available` thường thành `false`; khối vẫn giữ lại `detail` để người thuê biết vì sao
 * nút biến mất, như hộp thoại hợp đồng giữ lỗi khi trang đổi trạng thái.
 */
export default function GatewayPayButton({ request, amount, available, className }: GatewayPayButtonProps) {
  const navigate = useNavigate()
  const createMutation = useCreatePayment()

  if (!available) {
    return createMutation.error ? <ApiErrorAlert error={createMutation.error} className={className} /> : null
  }

  return (
    <section
      className={cn(
        'flex flex-col gap-4 rounded-xl border bg-card p-4 text-card-foreground shadow-sm md:p-6',
        className,
      )}
    >
      <div className="flex flex-col gap-1">
        <h2 className="text-lg font-bold">Thanh toán qua cổng</h2>
        <p className="text-sm text-muted-foreground">
          Trả toàn bộ số tiền, hệ thống tự ghi nhận, không cần chờ Chủ trọ xác nhận.
        </p>
      </div>

      <dl className="grid gap-x-4 gap-y-2 text-sm sm:grid-cols-[10rem_1fr]">
        <dt className="text-muted-foreground">Số tiền</dt>
        <dd>
          <MoneyText amount={amount} className="text-2xl font-bold text-primary" />
        </dd>
      </dl>

      <ApiErrorAlert error={createMutation.error} />

      <Button
        type="button"
        size="page"
        disabled={createMutation.isPending}
        onClick={() =>
          createMutation.mutate(request, {
            onSuccess: (payment) => void navigate(payment.paymentUrl),
          })
        }
      >
        <CreditCard />
        Thanh toán qua cổng
      </Button>
    </section>
  )
}
