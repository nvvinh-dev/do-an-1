import { useQuery } from '@tanstack/react-query'
import { getAdminComplaints } from '@/services/adminComplaintService'
import type { AdminComplaintListParams } from '@/types/complaintTypes'

/**
 * Mọi dữ liệu khiếu nại phía Admin (danh sách, chi tiết) nằm dưới khóa này: mỗi thao tác làm mới cả khóa vì
 * trạng thái hiện ở cả danh sách lẫn chi tiết.
 */
export const adminComplaintsQueryKey = ['admin', 'complaints'] as const

/** Danh sách khiếu nại cho Admin (AD5), mới gửi trước. */
export function useAdminComplaintList(params: AdminComplaintListParams) {
  return useQuery({
    queryKey: [...adminComplaintsQueryKey, 'list', params],
    queryFn: () => getAdminComplaints(params),
  })
}
