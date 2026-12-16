import { useMutation } from '@tanstack/react-query'
import { interpretRoomSearch } from '@/services/roomSearchService'

/**
 * Ô "Tìm bằng câu hỏi" ở P1. Không thử lại khi lỗi: `503` là AI lỗi, gọi lại ngay cũng không khác, và mỗi lần
 * gọi trừ vào hạn mức 20 lần mỗi giờ (FR-122).
 */
export function useInterpretRoomSearch() {
  return useMutation({ mutationFn: interpretRoomSearch, retry: false })
}
