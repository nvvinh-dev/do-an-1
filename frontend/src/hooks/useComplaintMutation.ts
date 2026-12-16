import { useMutation, useQueryClient } from '@tanstack/react-query'
import { complaintsQueryKey } from '@/hooks/useComplaintList'
import { getApiErrorInfo } from '@/lib/apiError'

/**
 * Gửi và bổ sung khiếu nại. Thành công thì làm mới mọi dữ liệu khiếu nại của người gửi. `409` khi bổ sung nghĩa là
 * khiếu nại đã đổi ở nơi khác (Admin vừa bác bỏ, hệ thống vừa đóng vì quá hạn): cũng tải lại để trang hiện đúng
 * trạng thái mới (docs/frontend-screens.md mục 1, S3).
 */
export function useComplaintMutation<TVariables = void, TData = void>(
  mutationFn: (variables: TVariables) => Promise<TData>,
) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: complaintsQueryKey }),
    onError: (error) => {
      if (getApiErrorInfo(error).status === 409) {
        void queryClient.invalidateQueries({ queryKey: complaintsQueryKey })
      }
    },
  })
}
