import { describe, expect, it } from 'vitest'
import { shouldReloadForStaleChunk } from '@/utils/reloadOnStaleChunk'

const NOW = 1_800_000_000_000

describe('shouldReloadForStaleChunk', () => {
  it('tải lại khi chưa từng tải lại vì chunk cũ trong tab này', () => {
    expect(shouldReloadForStaleChunk(null, NOW)).toBe(true)
  })

  it('không tải lại nếu vừa tải lại trong 10 giây, để chunk thật sự hỏng không làm trang tải lại mãi', () => {
    expect(shouldReloadForStaleChunk(String(NOW - 1_000), NOW)).toBe(false)
    expect(shouldReloadForStaleChunk(String(NOW - 9_999), NOW)).toBe(false)
  })

  it('tải lại nếu lần tải lại trước đã quá 10 giây (lại có bản build mới)', () => {
    expect(shouldReloadForStaleChunk(String(NOW - 10_000), NOW)).toBe(true)
    expect(shouldReloadForStaleChunk(String(NOW - 3_600_000), NOW)).toBe(true)
  })

  it('coi giá trị lưu không đọc được như chưa từng tải lại', () => {
    expect(shouldReloadForStaleChunk('abc', NOW)).toBe(true)
  })
})
