import { useQuery } from '@tanstack/react-query'
import { adminComplaintsQueryKey } from '@/hooks/useAdminComplaintList'
import { getAdminComplaint } from '@/services/adminComplaintService'

/** Chi tiết khiếu nại cho Admin (AD5). URL ảnh có hạn nên không giữ lại sau khi rời trang (`gcTime: 0`). */
export function useAdminComplaint(id: number) {
  return useQuery({
    queryKey: [...adminComplaintsQueryKey, 'detail', id],
    queryFn: () => getAdminComplaint(id),
    gcTime: 0,
  })
}
