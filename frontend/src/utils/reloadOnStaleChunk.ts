const LAST_RELOAD_KEY = 'smartrent.staleChunkReloadAt'
const MIN_RELOAD_INTERVAL_MS = 10_000

/**
 * Có nên tải lại trang khi không tải được file của một trang tải lười không. Không tải lại nếu vừa tải lại
 * trong 10 giây: khi đó file hỏng thật (mất mạng, server lỗi), để trang hiện `RouteErrorFallback` thay vì tải lại mãi.
 */
export function shouldReloadForStaleChunk(lastReloadAt: string | null, now: number): boolean {
  const last = Number(lastReloadAt)
  if (lastReloadAt === null || Number.isNaN(last)) {
    return true
  }
  return now - last >= MIN_RELOAD_INTERVAL_MS
}

/**
 * Mỗi lần build, tên file của các trang tải lười đổi theo nội dung. Tab mở từ trước lần build đó vẫn đòi file cũ,
 * nhận 404 và rơi vào khung lỗi khi bấm sang trang chưa tải. Vite báo trường hợp này bằng sự kiện `vite:preloadError`:
 * tải lại trang một lần để lấy `index.html` mới trỏ tới đúng file.
 */
export function reloadOnStaleChunk() {
  window.addEventListener('vite:preloadError', (event) => {
    const now = Date.now()
    if (!shouldReloadForStaleChunk(sessionStorage.getItem(LAST_RELOAD_KEY), now)) {
      return
    }
    sessionStorage.setItem(LAST_RELOAD_KEY, String(now))
    // Chặn lỗi đi tiếp để khung lỗi không chớp lên trước khi trang tải lại.
    event.preventDefault()
    window.location.reload()
  })
}
