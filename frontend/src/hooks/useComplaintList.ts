import { useQuery } from '@tanstack/react-query'
import { getComplaints } from '@/services/complaintService'
import type { ComplaintListParams } from '@/types/complaintTypes'

/**
 * Mọi dữ liệu khiếu nại của người gửi (danh sách, chi tiết) nằm dưới khóa này: gửi hay bổ sung làm mới cả khóa vì
 * trạng thái hiện ở cả danh sách lẫn chi tiết. Khác khóa của Admin (`['admin', 'complaints']`).
 */
export const complaintsQueryKey = ['complaints'] as const

/** Khiếu nại mình đã gửi (S3), mới gửi trước. */
export function useComplaintList(params: ComplaintListParams) {
  return useQuery({
    queryKey: [...complaintsQueryKey, 'list', params],
    queryFn: () => getComplaints(params),
  })
}
