import { useMutation, useQueryClient } from '@tanstack/react-query'
import { adminComplaintsQueryKey } from '@/hooks/useAdminComplaintList'
import { getApiErrorInfo } from '@/lib/apiError'
import { getComplaintTarget } from '@/services/adminComplaintService'

/**
 * Đọc dữ liệu liên kết của khiếu nại. Dùng `useMutation` dù là `GET`: mỗi lần gọi ghi một dòng nhật ký (BR-24) nên
 * chỉ được gọi đúng lúc Admin bấm, không tự tải lại khi quay lại tab và không lưu cache.
 */
export function useComplaintTarget(complaintId: number) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: () => getComplaintTarget(complaintId),
    gcTime: 0,
    onError: (error) => {
      if (getApiErrorInfo(error).status === 409) {
        void queryClient.invalidateQueries({ queryKey: adminComplaintsQueryKey })
      }
    },
  })
}
