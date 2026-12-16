import { describe, expect, it } from 'vitest'
import {
  getComplaintFormPath,
  getComplaintTargetLabel,
  getDefaultComplaintCategory,
  isListingAppeal,
  parseComplaintTarget,
} from '@/utils/complaintTarget'

const room = { code: 'A101', propertyName: 'Nhà trọ Hoa Sen' }

describe('getComplaintTargetLabel', () => {
  it('ghép như targetLabel của server khi biết phòng', () => {
    expect(getComplaintTargetLabel('Room', 5, room)).toBe('Phòng A101 · Nhà trọ Hoa Sen')
    expect(getComplaintTargetLabel('Invoice', 88, room)).toBe('Hóa đơn #88 · Phòng A101 · Nhà trọ Hoa Sen')
    expect(getComplaintTargetLabel('Contract', 12, room)).toBe('Hợp đồng #12 · Phòng A101 · Nhà trọ Hoa Sen')
    expect(getComplaintTargetLabel('MaintenanceRequest', 9, room)).toBe('Sự cố #9 · Phòng A101 · Nhà trọ Hoa Sen')
  })

  it('không biết phòng (mở thẳng URL) thì chỉ có loại và mã', () => {
    expect(getComplaintTargetLabel('Room', 5)).toBe('Phòng #5')
    expect(getComplaintTargetLabel('Invoice', 88, null)).toBe('Hóa đơn #88')
    expect(getComplaintTargetLabel('RoommateProfile', 3)).toBe('Hồ sơ ở ghép #3')
  })
})

describe('getDefaultComplaintCategory', () => {
  it('chọn sẵn theo đối tượng', () => {
    expect(getDefaultComplaintCategory('Room')).toBe('TinGiaMao')
    expect(getDefaultComplaintCategory('RoommateProfile')).toBe('QuayRoi')
    expect(getDefaultComplaintCategory('Contract')).toBe('ViPhamThoaThuan')
    expect(getDefaultComplaintCategory('MaintenanceRequest')).toBe('ViPhamThoaThuan')
  })

  it('Chủ trọ xin xem xét lại phòng của mình chọn Khác', () => {
    expect(getDefaultComplaintCategory('Room', { isListingAppeal: true })).toBe('Khac')
    expect(getDefaultComplaintCategory('Room', { isListingAppeal: false })).toBe('TinGiaMao')
  })

  it('hóa đơn thanh lý chọn Khấu trừ thanh lý, hóa đơn khác chọn Vi phạm thỏa thuận', () => {
    expect(getDefaultComplaintCategory('Invoice', { isSettlementInvoice: true })).toBe('KhauTruThanhLy')
    expect(getDefaultComplaintCategory('Invoice', { isSettlementInvoice: false })).toBe('ViPhamThoaThuan')
    expect(getDefaultComplaintCategory('Invoice')).toBe('ViPhamThoaThuan')
  })
})

describe('isListingAppeal', () => {
  it('chỉ Chủ trọ khiếu nại phòng là xin xem xét lại', () => {
    expect(isListingAppeal('Room', ['Landlord'])).toBe(true)
    expect(isListingAppeal('Room', ['Tenant'])).toBe(false)
    expect(isListingAppeal('Contract', ['Landlord'])).toBe(false)
    expect(isListingAppeal('Room', undefined)).toBe(false)
  })
})

describe('đường dẫn form gửi khiếu nại', () => {
  it('ghi rồi đọc lại được đúng đối tượng', () => {
    const path = getComplaintFormPath({ targetType: 'Invoice', targetId: 88 })
    expect(path).toBe('/complaints/new?targetType=Invoice&targetId=88')
    expect(parseComplaintTarget(new URLSearchParams(path.split('?')[1]))).toEqual({
      targetType: 'Invoice',
      targetId: 88,
    })
  })

  it('thiếu hoặc sai thì null', () => {
    const parse = (search: string) => parseComplaintTarget(new URLSearchParams(search))
    expect(parse('')).toBeNull()
    expect(parse('targetType=Room')).toBeNull()
    expect(parse('targetId=5')).toBeNull()
    expect(parse('targetType=Phong&targetId=5')).toBeNull()
    expect(parse('targetType=Room&targetId=0')).toBeNull()
    expect(parse('targetType=Room&targetId=-5')).toBeNull()
    expect(parse('targetType=Room&targetId=1.5')).toBeNull()
    expect(parse('targetType=Room&targetId=1e3')).toBeNull()
    expect(parse('targetType=Room&targetId=99999999999999999999')).toBeNull()
  })
})
