import { AxiosError, AxiosHeaders } from 'axios'
import { describe, expect, it } from 'vitest'
import { getApiErrorInfo } from '@/lib/apiError'

/** Lỗi Axios có response với mã và body ProblemDetails cho trước. */
function apiError(status: number, detail?: string): AxiosError {
  const config = { headers: new AxiosHeaders() }
  return new AxiosError('Request failed', 'ERR_BAD_REQUEST', config, null, {
    status,
    statusText: '',
    data: detail === undefined ? { status } : { status, detail },
    headers: {},
    config,
  })
}

const AI_DETAIL = 'Chức năng AI tạm thời không dùng được. Vui lòng dùng bộ lọc.'

describe('getApiErrorInfo với trust503Detail', () => {
  it('mặc định 503 hiện câu chung và cho thử lại', () => {
    const info = getApiErrorInfo(apiError(503, AI_DETAIL))
    expect(info.message).toBe('Hệ thống đang gặp sự cố. Vui lòng thử lại sau ít phút.')
    expect(info.canRetry).toBe(true)
  })

  it('bật thì 503 hiện detail của server, không gợi ý thử lại ngay', () => {
    const info = getApiErrorInfo(apiError(503, AI_DETAIL), { trust503Detail: true })
    expect(info).toEqual({ status: 503, message: AI_DETAIL, retryAfterSeconds: null, canRetry: false })
  })

  it('bật mà 503 không có detail thì vẫn hiện câu chung', () => {
    const info = getApiErrorInfo(apiError(503), { trust503Detail: true })
    expect(info.message).toBe('Hệ thống đang gặp sự cố. Vui lòng thử lại sau ít phút.')
  })

  it('500 không bị ảnh hưởng', () => {
    const info = getApiErrorInfo(apiError(500, 'lỗi nội bộ'), { trust503Detail: true })
    expect(info.message).toBe('Hệ thống đang gặp sự cố. Vui lòng thử lại sau ít phút.')
  })

  it('422 vẫn hiện detail như trước', () => {
    expect(getApiErrorInfo(apiError(422, 'Chưa hiểu câu hỏi.')).message).toBe('Chưa hiểu câu hỏi.')
  })
})
