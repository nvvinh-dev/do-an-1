import {
  COMPLAINT_CATEGORIES,
  COMPLAINT_STATUSES,
  COMPLAINT_TARGET_TYPES,
  type AdminComplaintListParams,
  type ComplaintCategory,
  type ComplaintListParams,
  type ComplaintStatus,
  type ComplaintTargetType,
} from '@/types/complaintTypes'

/** Khiếu nại đang chờ Admin làm gì đó, là bộ lọc mặc định của AD5 (docs/frontend-screens.md mục 7). */
export const NEEDS_ADMIN_STATUSES: readonly ComplaintStatus[] = ['ChoXuLy', 'DangXemXet']

/**
 * Khiếu nại chưa kết thúc, là lựa chọn Đang mở của S3 (docs/frontend-screens.md mục 4). Có khiếu nại ở một trong các
 * trạng thái này cho một đối tượng thì gửi thêm cho đối tượng đó bị từ chối `409` (FR-158).
 */
export const OPEN_COMPLAINT_STATUSES: readonly ComplaintStatus[] = ['ChoXuLy', 'DangXemXet', 'ChoBoSung']

/** Bộ lọc trạng thái của S3 trên URL: không có là mọi trạng thái, `open` là các trạng thái đang mở. */
export type OwnComplaintStatusFilter = ComplaintStatus | 'open' | undefined

export interface ComplaintFilters {
  status: OwnComplaintStatusFilter
  page: number
}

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

function parsePage(value: string | null): number {
  const page = Number(value)
  return Number.isInteger(page) && page > 1 && page <= MAX_PAGE ? page : 1
}

/**
 * Đọc bộ lọc của S3 (khiếu nại mình đã gửi) từ query của URL; trạng thái lạ (gõ tay, đường dẫn cũ) thì coi như mọi
 * trạng thái, không gửi lên server để nhận `400`.
 */
export function parseComplaintFilters(query: URLSearchParams): ComplaintFilters {
  const status = query.get('status')
  return {
    status: status === 'open' ? 'open' : COMPLAINT_STATUSES.find((value) => value === status),
    page: parsePage(query.get('page')),
  }
}

/** Query của URL cho bộ lọc của S3; bỏ trạng thái trống và trang 1. */
export function toComplaintQuery(filters: ComplaintFilters): URLSearchParams {
  const query = new URLSearchParams()
  if (filters.status) query.set('status', filters.status)
  if (filters.page > 1) query.set('page', String(filters.page))
  return query
}

/** Tham số gọi API của S3: `open` thì gửi các trạng thái đang mở, không có trạng thái thì không gửi `status`. */
export function toComplaintListParams({ status, page }: ComplaintFilters): ComplaintListParams {
  return {
    status: status === undefined ? undefined : status === 'open' ? OPEN_COMPLAINT_STATUSES : [status],
    page,
  }
}

/** Đọc bộ lọc của AD5 từ query của URL; giá trị lạ (gõ tay, đường dẫn cũ) thì coi như mặc định. */
export function parseAdminComplaintFilters(query: URLSearchParams): AdminComplaintFilters {
  const status = query.get('status')
  return {
    status: status === 'all' ? 'all' : COMPLAINT_STATUSES.find((value) => value === status),
    category: COMPLAINT_CATEGORIES.find((value) => value === query.get('category')),
    targetType: COMPLAINT_TARGET_TYPES.find((value) => value === query.get('targetType')),
    page: parsePage(query.get('page')),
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
