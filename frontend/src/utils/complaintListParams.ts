import {
  COMPLAINT_CATEGORIES,
  COMPLAINT_STATUSES,
  COMPLAINT_TARGET_TYPES,
  type AdminComplaintListParams,
  type ComplaintCategory,
  type ComplaintStatus,
  type ComplaintTargetType,
} from '@/types/complaintTypes'

/** Khiếu nại đang chờ Admin làm gì đó, là bộ lọc mặc định của AD5 (docs/frontend-screens.md mục 7). */
export const NEEDS_ADMIN_STATUSES: readonly ComplaintStatus[] = ['ChoXuLy', 'DangXemXet']

/** Bộ lọc trạng thái trên URL: không có là mặc định (cần xử lý), `all` là mọi trạng thái. */
export type ComplaintStatusFilter = ComplaintStatus | 'all' | undefined

export interface AdminComplaintFilters {
  status: ComplaintStatusFilter
  category: ComplaintCategory | undefined
  targetType: ComplaintTargetType | undefined
  page: number
}

// Trần của page ở server; số lớn hơn thì ASP.NET không đọc được.
const MAX_PAGE = 1_000_000

/** Đọc bộ lọc của AD5 từ query của URL; giá trị lạ (gõ tay, đường dẫn cũ) thì coi như mặc định. */
export function parseAdminComplaintFilters(query: URLSearchParams): AdminComplaintFilters {
  const status = query.get('status')
  const page = Number(query.get('page'))
  return {
    status: status === 'all' ? 'all' : COMPLAINT_STATUSES.find((value) => value === status),
    category: COMPLAINT_CATEGORIES.find((value) => value === query.get('category')),
    targetType: COMPLAINT_TARGET_TYPES.find((value) => value === query.get('targetType')),
    page: Number.isInteger(page) && page > 1 && page <= MAX_PAGE ? page : 1,
  }
}

/** Query của URL cho bộ lọc; bỏ trường mặc định và trang 1. */
export function toAdminComplaintQuery(filters: AdminComplaintFilters): URLSearchParams {
  const query = new URLSearchParams()
  if (filters.status) query.set('status', filters.status)
  if (filters.category) query.set('category', filters.category)
  if (filters.targetType) query.set('targetType', filters.targetType)
  if (filters.page > 1) query.set('page', String(filters.page))
  return query
}

/** Tham số gọi API: mặc định là các trạng thái cần Admin xử lý, `all` thì không gửi `status`. */
export function toAdminComplaintListParams({ status, ...rest }: AdminComplaintFilters): AdminComplaintListParams {
  return {
    ...rest,
    status: status === undefined ? NEEDS_ADMIN_STATUSES : status === 'all' ? undefined : [status],
  }
}
