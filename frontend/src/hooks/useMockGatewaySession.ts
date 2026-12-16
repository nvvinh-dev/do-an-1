import { useQuery } from '@tanstack/react-query'
import { getMockGatewaySession } from '@/services/paymentService'

export function mockGatewaySessionQueryKey(code: string) {
  return ['mock-gateway', 'sessions', code] as const
}

/** Thông tin trang cổng giả lập (T11); giao dịch không phải của người gọi, hoặc cổng đang tắt, trả `404`. */
export function useMockGatewaySession(code: string) {
  return useQuery({
    queryKey: mockGatewaySessionQueryKey(code),
    queryFn: () => getMockGatewaySession(code),
  })
}
