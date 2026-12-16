import { api } from '@/lib/api'
import type {
  AdminComplaintDetail,
  AdminComplaintListItem,
  AdminComplaintListParams,
  ComplaintTarget,
  ResolveComplaintRequest,
} from '@/types/complaintTypes'
import type { PagedResponse } from '@/types/paginationTypes'

// Khiếu nại phía Admin (AD5, docs/api-design.md mục 19).

export async function getAdminComplaints(
  params: AdminComplaintListParams,
): Promise<PagedResponse<AdminComplaintListItem>> {
  const response = await api.get<PagedResponse<AdminComplaintListItem>>('/admin/complaints', {
    params,
    // `status` lặp lại (`status=A&status=B`) như ASP.NET đọc mảng; mặc định axios viết `status[]=A`.
    paramsSerializer: { indexes: null },
  })
  return response.data
}

export async function getAdminComplaint(id: number): Promise<AdminComplaintDetail> {
  const response = await api.get<AdminComplaintDetail>(`/admin/complaints/${id}`)
  return response.data
}

// Mỗi lần gọi ghi một dòng nhật ký (BR-24) nên chỉ gọi khi Admin bấm xem. `409` khi khiếu nại không còn mở.
export async function getComplaintTarget(id: number): Promise<ComplaintTarget> {
  const response = await api.get<ComplaintTarget>(`/admin/complaints/${id}/target`)
  return response.data
}

// Bốn thao tác dưới trả `409` khi khiếu nại không ở trạng thái nhận thao tác đó.

export async function acceptComplaint(id: number): Promise<void> {
  await api.post(`/admin/complaints/${id}/accept`)
}

export async function requestComplaintInfo(id: number, note: string): Promise<void> {
  await api.post(`/admin/complaints/${id}/request-info`, { note })
}

export async function rejectComplaint(id: number, reason: string): Promise<void> {
  await api.post(`/admin/complaints/${id}/reject`, { reason })
}

// `422` khi biện pháp không đúng với khiếu nại; `409` còn do tài khoản đã khóa, phòng đã ẩn, Chủ trọ còn nghĩa vụ.
export async function resolveComplaint(id: number, request: ResolveComplaintRequest): Promise<void> {
  await api.post(`/admin/complaints/${id}/resolve`, request)
}
