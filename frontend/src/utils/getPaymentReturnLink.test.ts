import { describe, expect, it } from 'vitest'
import { getPaymentReturnLink } from '@/utils/getPaymentReturnLink'

describe('getPaymentReturnLink', () => {
  it('hóa đơn về chi tiết hóa đơn T5', () => {
    expect(getPaymentReturnLink({ purpose: 'HoaDon', invoiceId: 128, contractId: null })).toEqual({
      to: '/tenant/invoices/128',
      label: 'Về hóa đơn',
    })
  })

  it('tiền cọc về chi tiết hợp đồng T4', () => {
    expect(getPaymentReturnLink({ purpose: 'TienCoc', invoiceId: null, contractId: 36 })).toEqual({
      to: '/tenant/contracts/36',
      label: 'Về hợp đồng',
    })
  })

  it('thiếu mã của đúng loại khoản thì không có nút', () => {
    expect(getPaymentReturnLink({ purpose: 'HoaDon', invoiceId: null, contractId: 36 })).toBeNull()
    expect(getPaymentReturnLink({ purpose: 'TienCoc', invoiceId: 128, contractId: null })).toBeNull()
  })
})
