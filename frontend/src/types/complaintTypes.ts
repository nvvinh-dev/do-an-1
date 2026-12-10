import type { UserRole } from '@/types/authTypes'
import type { ContractDetail } from '@/types/contractTypes'
import type { InvoiceDetail } from '@/types/invoiceTypes'
import type { MaintenanceRequestDetail } from '@/types/maintenanceRequestTypes'
import type { RoommatePublicProfile } from '@/types/roommateTypes'
import type { RoomDetail, RoomVisibilityStatus } from '@/types/roomTypes'

/** Trạng thái khiếu nại, theo thứ tự trong vòng đời (docs/design-system.md mục 7). */
export const COMPLAINT_STATUSES = ['ChoXuLy', 'DangXemXet', 'ChoBoSung', 'DaXuLy', 'BacBo', 'DaDong'] as const

export type ComplaintStatus = (typeof COMPLAINT_STATUSES)[number]

export const COMPLAINT_CATEGORIES = [
  'TinGiaMao',
  'LuaDao',
  'ViPhamThoaThuan',
  'KhauTruThanhLy',
  'QuayRoi',
  'Khac',
] as const

export type ComplaintCategory = (typeof COMPLAINT_CATEGORIES)[number]

export const COMPLAINT_TARGET_TYPES = ['Room', 'Contract', 'Invoice', 'MaintenanceRequest', 'RoommateProfile'] as const

export type ComplaintTargetType = (typeof COMPLAINT_TARGET_TYPES)[number]

/** Biện pháp Admin áp dụng khi xử lý (docs/api-design.md mục 19). */
export const COMPLAINT_RESOLUTION_ACTIONS = [
  'CanhCao',
  'AnTin',
  'GoAnTin',
  'AnMoiTin',
  'GoAnMoiTin',
  'KhoaTaiKhoan',
  'ThuHoiVaiTroChuTro',
] as const

export type ComplaintResolutionAction = (typeof COMPLAINT_RESOLUTION_ACTIONS)[number]

/** Ảnh khiếu nại: URL có chữ ký, hết hạn sau 1 giờ. */
export interface ComplaintImage {
  url: string
}

/** Người trong khiếu nại, chỉ để hiển thị tên. */
export interface ComplaintUser {
  id: number
  fullName: string
}

/** Query của `GET /admin/complaints`; `status` gửi lặp lại, bỏ trống là mọi trạng thái. */
export interface AdminComplaintListParams {
  status?: readonly ComplaintStatus[]
  category?: ComplaintCategory
  targetType?: ComplaintTargetType
  page: number
}

/** Một dòng của `GET /admin/complaints`. */
export interface AdminComplaintListItem {
  id: number
  category: ComplaintCategory
  targetType: ComplaintTargetType
  targetId: number
  targetLabel: string
  status: ComplaintStatus
  createdAt: string
  complainant: ComplaintUser
  /** `null` khi Chủ trọ xin xem xét lại tin của mình. */
  accused: ComplaintUser | null
}

/** Người gửi khiếu nại; `isListingSuspended` là `null` khi không phải Chủ trọ. */
export interface ComplaintParty extends ComplaintUser {
  email: string
  role: UserRole
  isLocked: boolean
  isListingSuspended: boolean | null
}

/** Người bị khiếu nại; `hasOpenObligations` chỉ có khi là Chủ trọ (FR-168). */
export interface ComplaintAccused extends ComplaintParty {
  hasOpenObligations: boolean | null
}

/** Một lần Admin yêu cầu bổ sung; phần người gửi bổ sung là `null` khi chưa có. */
export interface AdminComplaintSupplement {
  id: number
  requestNote: string
  requestedAt: string
  requestedBy: ComplaintUser
  responseText: string | null
  respondedAt: string | null
  images: ComplaintImage[]
}

/** Response của `GET /admin/complaints/{id}`. */
export interface AdminComplaintDetail extends Omit<AdminComplaintListItem, 'complainant' | 'accused'> {
  description: string
  /** Chỉ có khi `targetType` là `Room`. */
  targetRoomVisibilityStatus: RoomVisibilityStatus | null
  complainant: ComplaintParty
  accused: ComplaintAccused | null
  acceptedAt: string | null
  acceptedBy: ComplaintUser | null
  images: ComplaintImage[]
  supplements: AdminComplaintSupplement[]
  /** Hạn bổ sung, chỉ có khi `ChoBoSung`. */
  supplementDeadline: string | null
  resolutionNote: string | null
  resolutionActions: ComplaintResolutionAction[] | null
  resolvedAt: string | null
  resolvedBy: ComplaintUser | null
  closedAt: string | null
}

/**
 * Response của `GET /admin/complaints/{id}/target` (BR-24): chỉ các trường đúng với đối tượng có giá trị. `path` của
 * ảnh là `null`, không có `paymentQr`. Hồ sơ ở ghép đã bị xóa thì `roommateProfile` là `null`.
 */
export interface ComplaintTarget {
  targetType: ComplaintTargetType
  targetId: number
  room: RoomDetail | null
  contract: ContractDetail | null
  invoice: InvoiceDetail | null
  maintenanceRequest: MaintenanceRequestDetail | null
  roommateProfile: RoommatePublicProfile | null
}

/** Body của `POST /admin/complaints/{id}/resolve`: kết luận tối đa 500 ký tự, ít nhất một biện pháp. */
export interface ResolveComplaintRequest {
  note: string
  actions: ComplaintResolutionAction[]
}
