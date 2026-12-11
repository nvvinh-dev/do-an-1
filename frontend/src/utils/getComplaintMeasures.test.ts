import { describe, expect, it } from 'vitest'
import type { ComplaintAccused } from '@/types/complaintTypes'
import { getComplaintMeasures } from '@/utils/getComplaintMeasures'

const landlord: ComplaintAccused = {
  id: 2,
  fullName: 'Nguyễn A',
  email: 'a@example.com',
  role: 'Landlord',
  isLocked: false,
  isListingSuspended: false,
  hasOpenObligations: false,
}
const tenant: ComplaintAccused = { ...landlord, role: 'Tenant', isListingSuspended: null, hasOpenObligations: null }

const enabled = (...args: Parameters<typeof getComplaintMeasures>) =>
  getComplaintMeasures(...args)
    .filter((measure) => measure.disabledReason === null)
    .map((measure) => measure.action)
const disabledReason = (action: string, ...args: Parameters<typeof getComplaintMeasures>) =>
  getComplaintMeasures(...args).find((measure) => measure.action === action)?.disabledReason

describe('getComplaintMeasures', () => {
  it('khiếu nại hóa đơn, người bị khiếu nại là Người thuê: chỉ cảnh cáo, khóa', () => {
    const complaint = { targetType: 'Invoice', targetRoomVisibilityStatus: null, accused: tenant } as const
    expect(enabled(complaint, [])).toEqual(['CanhCao', 'KhoaTaiKhoan'])
  })

  it('khiếu nại hợp đồng, người bị khiếu nại là Chủ trọ: thêm ẩn mọi tin, thu hồi vai trò', () => {
    const complaint = { targetType: 'Contract', targetRoomVisibilityStatus: null, accused: landlord } as const
    expect(enabled(complaint, [])).toEqual(['CanhCao', 'AnMoiTin', 'KhoaTaiKhoan', 'ThuHoiVaiTroChuTro'])
  })

  it('khiếu nại phòng: ẩn tin khi chưa bị Admin ẩn, gỡ ẩn khi đang bị Admin ẩn', () => {
    const room = { targetType: 'Room', accused: landlord } as const
    expect(enabled({ ...room, targetRoomVisibilityStatus: 'DangHienThi' }, [])).toContain('AnTin')
    expect(enabled({ ...room, targetRoomVisibilityStatus: 'DaAnBoiChuTro' }, [])).toContain('AnTin')
    const hidden = enabled({ ...room, targetRoomVisibilityStatus: 'DaAnBoiAdmin' }, [])
    expect(hidden).toContain('GoAnTin')
    expect(hidden).not.toContain('AnTin')
  })

  it('Chủ trọ xin xem xét lại: gỡ ẩn tin và gỡ ẩn mọi tin, không chọn cùng lúc', () => {
    const complaint = { targetType: 'Room', targetRoomVisibilityStatus: 'DaAnBoiAdmin', accused: null } as const
    expect(enabled(complaint, [])).toEqual(['GoAnTin', 'GoAnMoiTin'])
    expect(enabled(complaint, ['GoAnTin'])).toEqual(['GoAnTin'])
    expect(enabled(complaint, ['GoAnMoiTin'])).toEqual(['GoAnMoiTin'])
  })

  it('Chủ trọ xin xem xét lại qua phòng chưa bị Admin ẩn: ẩn tin và gỡ ẩn mọi tin, không chọn cùng lúc', () => {
    const complaint = { targetType: 'Room', targetRoomVisibilityStatus: 'DaAnBoiChuTro', accused: null } as const
    expect(enabled(complaint, [])).toEqual(['AnTin', 'GoAnMoiTin'])
    expect(enabled(complaint, ['AnTin'])).toEqual(['AnTin'])
    expect(disabledReason('GoAnMoiTin', complaint, ['AnTin'])).toBe('Không chọn cùng Ẩn tin.')
    expect(enabled(complaint, ['GoAnMoiTin'])).toEqual(['GoAnMoiTin'])
    expect(disabledReason('AnTin', complaint, ['GoAnMoiTin'])).toBe('Không chọn cùng Gỡ ẩn mọi tin.')
  })

  it('biện pháp đã chọn nhưng không còn áp dụng sau khi tải lại thì không khóa ô khác', () => {
    const room = { targetType: 'Room', accused: null } as const
    expect(enabled({ ...room, targetRoomVisibilityStatus: 'DaAnBoiAdmin' }, ['AnTin'])).toContain('GoAnMoiTin')
    expect(enabled({ ...room, targetRoomVisibilityStatus: 'DaAnBoiChuTro' }, ['GoAnTin'])).toContain('GoAnMoiTin')
  })

  it('tắt kèm lý do khi đã khóa, đang bị cấm đăng tin, còn nghĩa vụ', () => {
    const complaint = {
      targetType: 'Contract',
      targetRoomVisibilityStatus: null,
      accused: { ...landlord, isLocked: true, isListingSuspended: true, hasOpenObligations: true },
    } as const
    expect(enabled(complaint, [])).toEqual(['CanhCao'])
    expect(disabledReason('KhoaTaiKhoan', complaint, [])).toBe('Tài khoản đang bị khóa.')
    expect(disabledReason('AnMoiTin', complaint, [])).toBe('Chủ trọ đang bị cấm đăng tin.')
    expect(disabledReason('ThuHoiVaiTroChuTro', complaint, [])).toContain('hợp đồng chưa kết thúc')
  })
})
