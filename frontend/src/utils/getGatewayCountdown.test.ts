import { describe, expect, it } from 'vitest'
import { getGatewayCountdown } from '@/utils/getGatewayCountdown'

const NOW = new Date('2026-12-01T03:10:00Z')

describe('getGatewayCountdown', () => {
  it('hiện phút và giây còn lại của giao dịch 15 phút', () => {
    expect(getGatewayCountdown('2026-12-01T03:25:00Z', NOW)).toEqual({ text: '15:00', isExpired: false })
    expect(getGatewayCountdown('2026-12-01T03:14:05Z', NOW)).toEqual({ text: '04:05', isExpired: false })
  })

  it('làm tròn giây lên, chỉ hiện 00:00 khi đã tới hạn', () => {
    expect(getGatewayCountdown('2026-12-01T03:10:59.400Z', NOW)).toEqual({ text: '01:00', isExpired: false })
    expect(getGatewayCountdown('2026-12-01T03:10:00.200Z', NOW)).toEqual({ text: '00:01', isExpired: false })
  })

  it('đã hết hạn', () => {
    expect(getGatewayCountdown('2026-12-01T03:10:00Z', NOW)).toEqual({ text: '00:00', isExpired: true })
    expect(getGatewayCountdown('2026-12-01T03:00:00Z', NOW)).toEqual({ text: '00:00', isExpired: true })
  })

  it('giá trị không đọc được thì không hiện gì', () => {
    expect(getGatewayCountdown('không phải ngày', NOW)).toEqual({ text: '', isExpired: false })
  })
})
