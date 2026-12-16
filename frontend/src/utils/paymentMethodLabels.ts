import type { DepositReceivedMethod } from '@/types/paymentTypes'

const PAYMENT_METHOD_LABELS: Record<DepositReceivedMethod, string> = {
  TienMat: 'Tiền mặt',
  ChuyenKhoan: 'Chuyển khoản',
  CongThanhToan: 'Cổng thanh toán',
}

/** Nhãn tiếng Việt của hình thức tiền (nhận cọc, hoàn cọc, hoàn tất thanh lý). */
export function getPaymentMethodLabel(method: DepositReceivedMethod): string {
  return PAYMENT_METHOD_LABELS[method]
}
