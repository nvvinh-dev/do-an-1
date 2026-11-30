import { useMutation, useQueryClient } from '@tanstack/react-query'
import { mockGatewaySessionQueryKey } from '@/hooks/useMockGatewaySession'
import { paymentQueryKey } from '@/hooks/usePayment'
import { completeMockGatewaySession } from '@/services/paymentService'
import type { MockGatewayResult } from '@/types/paymentTypes'

/**
 * Chọn kết quả trên trang cổng giả lập (T11). Xong — kể cả `409` vì giao dịch đã kết thúc — thì xóa bản T12 đã lưu
 * của giao dịch này (người thuê mở T12 lúc còn "Chờ thanh toán" rồi quay lại cổng), để T12 chờ trạng thái mới từ
 * server thay vì hiện bản cũ trong lúc tải lại; trang cổng thì tải lại để ẩn ba nút.
 */
export function useCompleteMockGatewaySession(code: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (result: MockGatewayResult) => completeMockGatewaySession(code, result),
    onSettled: () => {
      queryClient.removeQueries({ queryKey: paymentQueryKey(code) })
      return queryClient.invalidateQueries({ queryKey: mockGatewaySessionQueryKey(code) })
    },
  })
}
