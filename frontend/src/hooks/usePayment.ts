import { useQuery } from '@tanstack/react-query'
import { getPayment } from '@/services/paymentService'

export const paymentsQueryKey = ['payments'] as const

export function paymentQueryKey(code: string) {
  return [...paymentsQueryKey, 'detail', code] as const
}

/** Trạng thái một giao dịch qua cổng (T12); giao dịch không phải của người gọi trả `404`. */
export function usePayment(code: string) {
  return useQuery({
    queryKey: paymentQueryKey(code),
    queryFn: () => getPayment(code),
  })
}
