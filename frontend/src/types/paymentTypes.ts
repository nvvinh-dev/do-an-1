/** Hình thức tiền Chủ trọ chọn khi nhận cọc, hoàn cọc và hoàn tất thanh lý (docs/api-design.md mục 8, "Hình thức tiền"). */
export type PaymentMethod = 'TienMat' | 'ChuyenKhoan'

/**
 * Hình thức nhận cọc server trả về: ngoài hai hình thức Chủ trọ chọn, `CongThanhToan` do hệ thống ghi khi người
 * thuê trả cọc qua cổng thanh toán giả lập (BR-29).
 */
export type DepositReceivedMethod = PaymentMethod | 'CongThanhToan'

/** Body `POST /payments`: đúng một trong hai trường; server tự tính số tiền (docs/api-design.md mục 9.2). */
export type CreatePaymentRequest = { invoiceId: number } | { contractId: number }

/**
 * Trường `paymentQr` của hợp đồng chờ nhận cọc và hóa đơn chưa thanh toán (docs/api-design.md mục 9.1).
 * Trình duyệt tự dựng chuỗi VietQR từ các trường này, không gửi ra dịch vụ bên ngoài.
 */
export interface PaymentQr {
  bankBin: string
  accountNumber: string
  accountName: string
  amount: number
  transferContent: string
}

/** Khoản trả qua cổng thanh toán giả lập: hóa đơn hoặc tiền cọc của hợp đồng (docs/database-design.md mục 6.4). */
export type PaymentPurpose = 'HoaDon' | 'TienCoc'

/** Vòng đời giao dịch qua cổng (tài liệu phân tích mục 8.10); chỉ `ChoThanhToan` còn chọn được kết quả. */
export type PaymentTransactionStatus = 'ChoThanhToan' | 'ThanhCong' | 'ThatBai' | 'DaHuy' | 'HetHan'

/** `GET /payments/{code}` — cùng cấu trúc với response của `POST /payments` (docs/api-design.md mục 9.2). */
export interface PaymentTransaction {
  code: string
  purpose: PaymentPurpose
  /** Có giá trị khi `purpose` = `HoaDon`. */
  invoiceId: number | null
  /** Có giá trị khi `purpose` = `TienCoc`. */
  contractId: number | null
  /** Server tính lúc tạo: phần còn phải trả của hóa đơn, hoặc tiền cọc. */
  amount: number
  status: PaymentTransactionStatus
  createdAt: string
  expiresAt: string
  completedAt: string | null
  /** Có khi `status` = `ThatBai`, câu tiếng Việt do server viết. */
  failureReason: string | null
  /** Trang cổng giả lập (T11), ví dụ `/mock-gateway/SR261201A7K2Q9`. */
  paymentUrl: string
}

/** `GET /mock-gateway/sessions/{code}` — thông tin trang cổng giả lập hiển thị. */
export interface MockGatewaySession {
  code: string
  merchantName: string
  /** Server dựng: kỳ, phòng, khu trọ của hóa đơn, hoặc "Tiền cọc hợp đồng phòng ...". */
  description: string
  amount: number
  status: PaymentTransactionStatus
  expiresAt: string
}

/** Kết quả người thuê chọn trên trang cổng giả lập. */
export type MockGatewayResult = 'ThanhCong' | 'ThatBai' | 'Huy'

/** Response `200` của `POST /mock-gateway/sessions/{code}/complete`: trạng thái sau khi xử lý. */
export interface CompleteMockGatewayResponse {
  code: string
  status: PaymentTransactionStatus
}
