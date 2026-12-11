import { api } from '@/lib/api'
import type {
  ComplaintDetail,
  ComplaintListItem,
  ComplaintListParams,
  SubmitComplaintRequest,
  SupplementComplaintRequest,
} from '@/types/complaintTypes'
import type { PagedResponse } from '@/types/paginationTypes'

// Khiếu nại phía người gửi (S3, docs/api-design.md mục 19). Khiếu nại không phải của mình trả `404`.

export async function getComplaints(params: ComplaintListParams): Promise<PagedResponse<ComplaintListItem>> {
  const response = await api.get<PagedResponse<ComplaintListItem>>('/complaints', {
    params,
    // `status` lặp lại (`status=A&status=B`) như ASP.NET đọc mảng; mặc định axios viết `status[]=A`.
    paramsSerializer: { indexes: null },
  })
  return response.data
}

export async function getComplaint(id: number): Promise<ComplaintDetail> {
  const response = await api.get<ComplaintDetail>(`/complaints/${id}`)
  return response.data
}

// `404` khi không gửi được khiếu nại cho đối tượng; `409` khi đã có khiếu nại đang mở cho đối tượng (FR-158);
// `422` khi ảnh không phải `AnhKhieuNai` của người gọi.
export async function submitComplaint(request: SubmitComplaintRequest): Promise<ComplaintDetail> {
  const response = await api.post<ComplaintDetail>('/complaints', request)
  return response.data
}

// `409` khi khiếu nại không còn chờ bổ sung, hoặc đã quá 168 giờ kể từ lần Admin yêu cầu.
export async function supplementComplaint(id: number, request: SupplementComplaintRequest): Promise<void> {
  await api.post(`/complaints/${id}/supplement`, request)
}
