import { describe, expect, it } from 'vitest'
import type { BillingQueueItem } from '@/types/invoiceTypes'
import {
  emptyBillingRow,
  formatBillingBatchSummary,
  getBillingPreviewRequest,
  getBillingRowState,
  toBillingInvoiceRequest,
  validateBillingMeter,
} from '@/utils/billingForm'

const item: BillingQueueItem = {
  contractId: 36,
  roomCode: 'P101',
  propertyName: 'Nhà trọ Hoa Sen',
  tenantName: 'Nguyễn Văn A',
  electricityUnitPrice: 3500,
  waterUnitPrice: 15000,
  periodStart: '2026-12-01',
  periodEnd: '2026-12-31',
  daysCharged: 31,
  daysInMonth: 31,
  previousElectricityIndex: 1250,
  previousWaterIndex: 84.5,
  draftInvoiceId: null,
}

const photo = { path: 'landlord/7/AnhDongHo/a.jpg', url: null }

describe('getBillingRowState', () => {
  it('dòng chưa nhập gì là empty, bỏ qua khi lưu', () => {
    expect(getBillingRowState(emptyBillingRow(), item)).toBe('empty')
  })

  it('đủ hai chỉ số không nhỏ hơn chỉ số cũ là ready, nhận dấu phẩy thập phân', () => {
    const values = { ...emptyBillingRow(), currentElectricityIndex: '1330', currentWaterIndex: '89,5' }
    expect(getBillingRowState(values, item)).toBe('ready')
  })

  it('mới nhập chỉ số điện là invalid, ô nước báo bắt buộc', () => {
    const values = { ...emptyBillingRow(), currentElectricityIndex: '1330' }
    expect(getBillingRowState(values, item)).toBe('invalid')
    expect(validateBillingMeter(values.currentWaterIndex, 84.5, values)).toBe('Vui lòng nhập chỉ số.')
  })

  it('chỉ chọn ảnh mà chưa nhập chỉ số là invalid', () => {
    const values = { ...emptyBillingRow(), electricityPhoto: [photo] }
    expect(getBillingRowState(values, item)).toBe('invalid')
  })

  it('chỉ số nước 84 nhỏ hơn chỉ số cũ 84,5 là invalid', () => {
    const values = { ...emptyBillingRow(), currentElectricityIndex: '1330', currentWaterIndex: '84' }
    expect(getBillingRowState(values, item)).toBe('invalid')
    expect(validateBillingMeter('84', 84.5, values)).toBe('Chỉ số mới không được nhỏ hơn chỉ số cũ.')
  })
})

describe('toBillingInvoiceRequest', () => {
  it('đổi chuỗi sang số, gửi path ảnh, không có dòng điều chỉnh', () => {
    const values = {
      currentElectricityIndex: '1330',
      currentWaterIndex: '89,5',
      electricityPhoto: [photo],
      waterPhoto: [],
    }
    expect(toBillingInvoiceRequest(values)).toEqual({
      currentElectricityIndex: 1330,
      currentWaterIndex: 89.5,
      electricityMeterPhotoPath: photo.path,
      waterMeterPhotoPath: null,
      adjustmentLines: [],
    })
  })
})

describe('getBillingPreviewRequest', () => {
  it('dòng chưa đủ thì không gọi xem trước', () => {
    expect(getBillingPreviewRequest({ ...emptyBillingRow(), currentElectricityIndex: '1330' }, item)).toBeNull()
  })

  it('dòng đủ thì gửi chỉ số, bỏ ảnh', () => {
    const values = { currentElectricityIndex: '1330', currentWaterIndex: '89', electricityPhoto: [photo], waterPhoto: [] }
    expect(getBillingPreviewRequest(values, item)).toEqual({
      currentElectricityIndex: 1330,
      currentWaterIndex: 89,
      electricityMeterPhotoPath: null,
      waterMeterPhotoPath: null,
      adjustmentLines: [],
    })
  })
})

describe('formatBillingBatchSummary', () => {
  it('không có dòng lỗi', () => {
    expect(formatBillingBatchSummary('save', 3, 0)).toBe('Đã lưu 3 hóa đơn nháp.')
  })

  it('có dòng lỗi thì nhắc xem tại dòng', () => {
    expect(formatBillingBatchSummary('issue', 2, 1)).toBe('Đã phát hành 2 hóa đơn, 1 phòng lỗi — xem lý do tại từng dòng.')
  })
})
