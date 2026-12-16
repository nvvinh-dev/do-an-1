import type { AdminComplaintDetail, ComplaintResolutionAction } from '@/types/complaintTypes'
import { COMPLAINT_ACTION_LABELS } from '@/utils/complaintLabels'

export interface ComplaintMeasure {
  action: ComplaintResolutionAction
  /** Biện pháp làm gì, để Admin biết hậu quả trước khi chọn. */
  effect: string
  /** Có giá trị thì không chọn được, kèm lý do để hiện cạnh ô chọn. */
  disabledReason: string | null
}

/** Phần của khiếu nại quyết định biện pháp nào dùng được. */
type MeasureContext = Pick<
  AdminComplaintDetail,
  'targetType' | 'targetRoomVisibilityStatus' | 'accused' | 'complainant'
>

/**
 * Các biện pháp đúng với khiếu nại, theo bảng ở docs/api-design.md mục 19 và điều kiện tắt ở docs/frontend-screens.md
 * AD5. `selected` là các biện pháp đang chọn: Gỡ ẩn mọi tin trái với Ẩn tin và trùng việc với Gỡ ẩn tin nên không chọn
 * cùng lúc được. Chỉ để trải nghiệm, server vẫn kiểm tra lại.
 */
export function getComplaintMeasures(
  complaint: MeasureContext,
  selected: readonly ComplaintResolutionAction[],
): ComplaintMeasure[] {
  const { accused, complainant, targetType, targetRoomVisibilityStatus } = complaint
  const isLandlordAccused = accused?.role === 'Landlord'
  // Chủ trọ của phòng: không có người bị khiếu nại thì là người gửi, xin xem xét lại tin của mình.
  const revokedReason = (accused ?? complainant).role === 'Landlord' ? null : 'Chủ trọ đã bị thu hồi vai trò.'
  // Gỡ ẩn mọi tin đã tắt vì thu hồi vai trò mà còn sót trong `selected` thì bỏ qua, không khóa ô khác.
  const unhidesAll = revokedReason === null && selected.includes('GoAnMoiTin')
  // Phòng chỉ có một trong hai biện pháp Ẩn tin, Gỡ ẩn tin; biện pháp kia còn sót trong `selected` thì bỏ qua.
  const roomAction =
    targetType !== 'Room' ? null : targetRoomVisibilityStatus === 'DaAnBoiAdmin' ? 'GoAnTin' : 'AnTin'
  const measures: ComplaintMeasure[] = []
  const add = (action: ComplaintResolutionAction, effect: string, disabledReason: string | null = null) =>
    measures.push({ action, effect, disabledReason })

  if (accused) {
    add('CanhCao', 'Ghi vào kết quả và báo cho người bị khiếu nại, không đổi gì của tài khoản.')
  }
  if (roomAction === 'GoAnTin') {
    add(
      'GoAnTin',
      'Phòng về trạng thái đã ẩn, Chủ trọ tự bật hiển thị lại.',
      revokedReason ?? (unhidesAll ? 'Đã gồm trong Gỡ ẩn mọi tin.' : null),
    )
  }
  if (roomAction === 'AnTin') {
    add(
      'AnTin',
      'Phòng rời kết quả tìm kiếm, các yêu cầu thuê đang chờ duyệt bị từ chối.',
      unhidesAll ? 'Không chọn cùng Gỡ ẩn mọi tin.' : null,
    )
  }
  if (!accused) {
    add(
      'GoAnMoiTin',
      'Gỡ cấm đăng tin và gỡ ẩn mọi phòng bị Admin ẩn của Chủ trọ.',
      revokedReason ??
        (roomAction !== null && selected.includes(roomAction)
          ? `Không chọn cùng ${COMPLAINT_ACTION_LABELS[roomAction]}.`
          : null),
    )
  }
  if (isLandlordAccused) {
    add(
      'AnMoiTin',
      'Ẩn mọi phòng và cấm Chủ trọ đăng tin, các yêu cầu thuê đang chờ duyệt bị từ chối.',
      accused.isListingSuspended ? 'Chủ trọ đang bị cấm đăng tin.' : null,
    )
  }
  if (accused) {
    add(
      'KhoaTaiKhoan',
      'Người bị khiếu nại không đăng nhập được, kết luận là lý do khóa.',
      accused.isLocked ? 'Tài khoản đang bị khóa.' : null,
    )
  }
  if (isLandlordAccused) {
    add(
      'ThuHoiVaiTroChuTro',
      'Tài khoản về Người thuê, mọi phòng bị ẩn và các yêu cầu thuê đang mở bị từ chối.',
      accused.hasOpenObligations
        ? 'Chủ trọ còn hợp đồng chưa kết thúc, hóa đơn chưa thu hoặc tiền cọc chưa hoàn.'
        : null,
    )
  }
  return measures
}
