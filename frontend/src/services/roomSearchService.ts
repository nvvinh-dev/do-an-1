import { api } from '@/lib/api'
import type { PagedResponse } from '@/types/paginationTypes'
import type {
  InterpretRoomSearchResponse,
  PublicRoomDetail,
  RoomSearchItem,
  RoomSearchParams,
} from '@/types/roomSearchTypes'
import { toRoomSearchQuery } from '@/utils/roomSearchParams'

// Tìm phòng công khai (docs/api-design.md mục 6); 60 lần mỗi phút theo IP, quá thì `429`.

/**
 * Gửi query đúng như trên URL của P1: `amenityIds` lặp lại (`amenityIds=1&amenityIds=2`) như backend
 * nhận, không theo dạng `amenityIds[]=1` mặc định của axios.
 */
export async function searchRooms(params: RoomSearchParams): Promise<PagedResponse<RoomSearchItem>> {
  const response = await api.get<PagedResponse<RoomSearchItem>>('/rooms/search', {
    params: toRoomSearchQuery(params),
  })
  return response.data
}

/** Phòng ẩn, không còn cho thuê hay của Chủ trọ bị khóa trả `404` như phòng không tồn tại (BR-05). */
export async function getPublicRoom(id: number): Promise<PublicRoomDetail> {
  const response = await api.get<PublicRoomDetail>(`/rooms/${id}/public`)
  return response.data
}

/**
 * Chuyển câu tìm phòng tự nhiên thành bộ lọc (docs/api-design.md mục 16), không trả danh sách phòng. Cần đăng
 * nhập; câu rỗng hoặc quá 300 ký tự thì `400`; không rút ra được bộ lọc nào thì `422`; quá 20 lần mỗi giờ thì
 * `429`; AI lỗi, hết hạn mức hoặc chưa cấu hình thì `503`. `422` và `503` đều có `detail` tiếng Việt.
 */
export async function interpretRoomSearch(query: string): Promise<InterpretRoomSearchResponse> {
  const response = await api.post<InterpretRoomSearchResponse>('/rooms/search/interpret', { query })
  return response.data
}
