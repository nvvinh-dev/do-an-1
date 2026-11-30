import type { PaymentTransaction } from '@/types/paymentTypes'

interface PaymentReturnLink {
  to: string
  label: string
}

/**
 * Nút quay về khoản vừa trả trên trang kết quả (T12, docs/frontend-screens.md mục 5): hóa đơn về T5 theo
 * `invoiceId`, tiền cọc về T4 theo `contractId`. Thiếu mã thì không có nút — không đoán đường dẫn.
 */
export function getPaymentReturnLink(
  payment: Pick<PaymentTransaction, 'purpose' | 'invoiceId' | 'contractId'>,
): PaymentReturnLink | null {
  if (payment.purpose === 'HoaDon' && payment.invoiceId !== null) {
    return { to: `/tenant/invoices/${payment.invoiceId}`, label: 'Về hóa đơn' }
  }
  if (payment.purpose === 'TienCoc' && payment.contractId !== null) {
    return { to: `/tenant/contracts/${payment.contractId}`, label: 'Về hợp đồng' }
  }
  return null
}
