import { useQuery } from '@tanstack/react-query'
import { complaintsQueryKey } from '@/hooks/useComplaintList'
import { getComplaint } from '@/services/complaintService'

/** Chi tiết khiếu nại của người gửi (S3). URL ảnh có hạn nên không giữ lại sau khi rời trang (`gcTime: 0`). */
export function useComplaint(id: number) {
  return useQuery({
    queryKey: [...complaintsQueryKey, 'detail', id],
    queryFn: () => getComplaint(id),
    gcTime: 0,
  })
}
