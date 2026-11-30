const MS_PER_SECOND = 1000

interface GatewayCountdown {
  /** "mm:ss" thời gian còn lại; hết hạn thì "00:00". */
  text: string
  isExpired: boolean
}

/**
 * Đếm ngược tới `expiresAt` của giao dịch qua cổng (15 phút, docs/api-design.md mục 9.2) dạng `mm:ss`, cho trang
 * cổng giả lập (T11). Khác `getCountdown` ("còn X giờ") vì hạn chỉ tính bằng phút. Số giây làm tròn lên trước khi
 * tách phút, giây: còn 59,4 giây hiện "01:00", còn 0,2 giây hiện "00:01", chỉ hiện "00:00" khi đã tới hạn. Chỉ để
 * hiển thị; hết hạn thật do server tự kiểm tra ở mỗi request.
 */
export function getGatewayCountdown(expiresAt: string | Date, now: Date = new Date()): GatewayCountdown {
  const remainingMs = new Date(expiresAt).getTime() - now.getTime()

  if (Number.isNaN(remainingMs)) {
    return { text: '', isExpired: false }
  }
  if (remainingMs <= 0) {
    return { text: '00:00', isExpired: true }
  }

  const totalSeconds = Math.ceil(remainingMs / MS_PER_SECOND)
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds % 60
  return { text: `${pad(minutes)}:${pad(seconds)}`, isExpired: false }
}

function pad(value: number): string {
  return String(value).padStart(2, '0')
}
