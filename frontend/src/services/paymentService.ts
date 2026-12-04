import { api } from '@/lib/api'
import type {
  CompleteMockGatewayResponse,
  CreatePaymentRequest,
  MockGatewayResult,
  MockGatewaySession,
  PaymentTransaction,
} from '@/types/paymentTypes'

// Cổng thanh toán giả lập (docs/api-design.md mục 9.2). Chỉ Người thuê đã tạo giao dịch gọi được; giao dịch
// không tồn tại hoặc không phải của người gọi trả `404`. Cổng đang tắt thì hai endpoint `mock-gateway` trả `404`.

// Tạo giao dịch cho hóa đơn hoặc tiền cọc; server tự tính số tiền và trả `paymentUrl` của trang cổng (T11). Khoản
// không còn chờ trả, đã quá hạn giữ chỗ hoặc cổng đang tắt trả `409`; khoản đang có giao dịch chờ thì giao dịch cũ bị hủy.
export async function createPayment(request: CreatePaymentRequest): Promise<PaymentTransaction> {
  const response = await api.post<PaymentTransaction>('/payments', request)
  return response.data
}

// Trạng thái giao dịch cho trang kết quả (T12). Còn `ChoThanhToan` mà đã quá `expiresAt` thì server chuyển
// `HetHan` rồi trả trạng thái mới.
export async function getPayment(code: string): Promise<PaymentTransaction> {
  const response = await api.get<PaymentTransaction>(`/payments/${encodeURIComponent(code)}`)
  return response.data
}

// Thông tin trang cổng (T11). Giao dịch đã kết thúc vẫn trả về để trang báo "Giao dịch đã kết thúc".
export async function getMockGatewaySession(code: string): Promise<MockGatewaySession> {
  const response = await api.get<MockGatewaySession>(`/mock-gateway/sessions/${encodeURIComponent(code)}`)
  return response.data
}

// Người thuê chọn kết quả trên trang cổng. Giao dịch không còn `ChoThanhToan` hoặc đã quá hạn trả `409`. Chọn
// `ThanhCong` vẫn có thể ra `ThatBai` khi khoản đó không còn chờ trả; lý do nằm ở `failureReason` của T12.
export async function completeMockGatewaySession(
  code: string,
  result: MockGatewayResult,
): Promise<CompleteMockGatewayResponse> {
  const response = await api.post<CompleteMockGatewayResponse>(
    `/mock-gateway/sessions/${encodeURIComponent(code)}/complete`,
    { result },
  )
  return response.data
}
