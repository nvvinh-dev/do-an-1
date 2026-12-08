import { useMutation, useQueryClient } from '@tanstack/react-query'
import { contractsQueryKey } from '@/hooks/useContractList'
import { invoicesQueryKey } from '@/hooks/useInvoice'
import { getApiErrorInfo } from '@/lib/apiError'
import { createPayment } from '@/services/paymentService'

/**
 * Tạo giao dịch qua cổng cho tiền cọc (T4) hoặc hóa đơn (T5). Chưa có tiền nào được ghi nhận nên thành công không
 * làm mới gì; trang gọi tự chuyển sang `paymentUrl`. `409` nghĩa là khoản đó đã đổi ở nơi khác (Chủ trọ vừa xác nhận
 * cọc, hóa đơn đang chờ xác nhận, quá hạn giữ chỗ, cổng vừa tắt): tải lại hợp đồng hoặc hóa đơn để trang hiện đúng.
 */
export function useCreatePayment() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: createPayment,
    onError: (error, request) => {
      if (getApiErrorInfo(error).status === 409) {
        void queryClient.invalidateQueries({ queryKey: 'contractId' in request ? contractsQueryKey : invoicesQueryKey })
      }
    },
  })
}
