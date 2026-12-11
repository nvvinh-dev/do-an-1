import type { UserRole } from '@/types/authTypes'
import {
  COMPLAINT_TARGET_TYPES,
  type ComplaintCategory,
  type ComplaintTargetType,
} from '@/types/complaintTypes'
import { COMPLAINT_TARGET_TYPE_LABELS } from '@/utils/complaintLabels'

/** Đối tượng bị khiếu nại, đọc từ query của form gửi (`/complaints/new?targetType=…&targetId=…`). */
export interface ComplaintTargetRef {
  targetType: ComplaintTargetType
  targetId: number
}

/**
 * `state` của liên kết mở form gửi khiếu nại từ trang đối tượng (docs/frontend-screens.md S3). Mở thẳng URL thì không
 * có `state`: form hiện loại và mã đối tượng, loại vi phạm chọn theo loại đối tượng.
 */
export interface ComplaintFormLocationState {
  targetLabel?: string
  defaultCategory?: ComplaintCategory
}

/** Phòng của đối tượng, để nhãn ghép giống `targetLabel` server trả ở danh sách. */
export interface ComplaintTargetRoom {
  code: string
  propertyName: string
}

/**
 * Nhãn đối tượng hiện ở đầu form, cùng cách ghép với `targetLabel` của server: "Phòng A101 · Nhà trọ Hoa Sen",
 * "Hóa đơn #88 · Phòng A101 · Nhà trọ Hoa Sen". Không có phòng thì chỉ có loại và mã, ví dụ "Hợp đồng #12".
 */
export function getComplaintTargetLabel(
  targetType: ComplaintTargetType,
  targetId: number,
  room?: ComplaintTargetRoom | null,
): string {
  const head = `${COMPLAINT_TARGET_TYPE_LABELS[targetType]} #${targetId}`
  if (!room) return head

  const roomPart = `Phòng ${room.code} · ${room.propertyName}`
  return targetType === 'Room' ? roomPart : `${head} · ${roomPart}`
}

/**
 * Chủ trọ khiếu nại phòng là xin xem xét lại tin của chính mình (FR-157): server chỉ nhận phòng của họ, và khiếu nại
 * không có người bị khiếu nại.
 */
export function isListingAppeal(targetType: ComplaintTargetType, roles: readonly UserRole[] | undefined): boolean {
  return targetType === 'Room' && (roles?.includes('Landlord') ?? false)
}

/**
 * Loại vi phạm chọn sẵn trên form (docs/frontend-screens.md S3): phòng → Tin đăng giả mạo, riêng Chủ trọ xin xem xét
 * lại → Khác; hóa đơn thanh lý → Khấu trừ thanh lý, hồ sơ ở ghép → Quấy rối, còn lại → Vi phạm thỏa thuận. Người gửi
 * vẫn đổi được.
 */
export function getDefaultComplaintCategory(
  targetType: ComplaintTargetType,
  options?: { isSettlementInvoice?: boolean; isListingAppeal?: boolean },
): ComplaintCategory {
  switch (targetType) {
    case 'Room':
      return options?.isListingAppeal ? 'Khac' : 'TinGiaMao'
    case 'RoommateProfile':
      return 'QuayRoi'
    case 'Invoice':
      return options?.isSettlementInvoice ? 'KhauTruThanhLy' : 'ViPhamThoaThuan'
    default:
      return 'ViPhamThoaThuan'
  }
}

/** Đường dẫn form gửi khiếu nại cho một đối tượng. */
export function getComplaintFormPath({ targetType, targetId }: ComplaintTargetRef): string {
  const query = new URLSearchParams({ targetType, targetId: String(targetId) })
  return `/complaints/new?${query.toString()}`
}

/** Đọc đối tượng từ query của form; thiếu hoặc sai (gõ tay, đường dẫn cũ) thì `null`, không gửi lên server. */
export function parseComplaintTarget(query: URLSearchParams): ComplaintTargetRef | null {
  const targetType = COMPLAINT_TARGET_TYPES.find((value) => value === query.get('targetType'))
  const rawId = query.get('targetId') ?? ''
  const targetId = Number(rawId)
  if (!targetType || !/^\d+$/.test(rawId) || !Number.isSafeInteger(targetId) || targetId <= 0) {
    return null
  }
  return { targetType, targetId }
}
