import type { PaymentQr } from '@/types/paymentTypes'

/** Trạng thái hóa đơn, theo thứ tự trong vòng đời (docs/design-system.md mục 7). */
export const INVOICE_STATUSES = [
  'Nhap',
  'ChuaThanhToan',
  'ChoXacNhan',
  'ThanhToanMotPhan',
  'QuaHan',
  'DaThanhToan',
  'DaHuy',
  'DaChuyenThanhLy',
  'ChoNguoiThueXacNhan',
  'ChoHoanCoc',
] as const

export type InvoiceStatus = (typeof INVOICE_STATUSES)[number]

/** `DinhKy`: hóa đơn hằng tháng; `ThanhLy`: hóa đơn thanh lý khi trả phòng. */
export type InvoiceType = 'DinhKy' | 'ThanhLy'

/** Một dòng của `GET /contracts/{contractId}/invoices` (docs/api-design.md mục 9), kỳ mới trước. */
export interface ContractInvoiceListItem {
  id: number
  type: InvoiceType
  /** Ngày thuần `YYYY-MM-DD`. */
  periodStart: string
  periodEnd: string
  totalAmount: number
  paidAmount: number
  status: InvoiceStatus
  issuedAt: string | null
  dueDate: string | null
}

/** Một dòng của `GET /invoices` (docs/api-design.md mục 9): như danh sách theo hợp đồng, thêm phòng và người thuê. */
export interface InvoiceListItem extends ContractInvoiceListItem {
  contractId: number
  roomCode: string
  propertyName: string
  tenantName: string
}

/** Query của `GET /invoices`. `propertyId` chỉ Chủ trọ dùng; Người thuê gửi thì server bỏ qua. */
export interface InvoiceListParams {
  status?: InvoiceStatus
  /** Tháng của `periodStart`, dạng `YYYY-MM`. */
  month?: string
  propertyId?: number
  type?: InvoiceType
  /** `urgency`: quá hạn trước, rồi còn phải trả theo hạn gần nhất, còn lại kỳ mới trước; bỏ trống thì kỳ mới trước. */
  sortBy?: 'urgency'
  page?: number
}

/**
 * Loại dòng chi tiết. Chủ trọ chỉ gửi `BoiThuongHuHong`, `PhiPhat`, `DieuChinhKhac`; `CongNoKyTruoc` và
 * `KhauTruTienCoc` do server tự thêm vào hóa đơn thanh lý (docs/api-design.md mục 10).
 */
export type InvoiceLineCategory = 'CongNoKyTruoc' | 'BoiThuongHuHong' | 'PhiPhat' | 'KhauTruTienCoc' | 'DieuChinhKhac'

/** Một dòng của hóa đơn: số tiền dương là khoản phải thu, âm là khoản trừ. */
export interface InvoiceLine {
  category: InvoiceLineCategory
  description: string
  amount: number
  /** URL có chữ ký, hết hạn sau 1 giờ (docs/api-design.md mục 14). */
  evidenceUrl: string | null
  /** `path` đã lưu của ảnh hư hỏng, chỉ Chủ trọ sở hữu nhận; gửi lại khi sửa để giữ ảnh. */
  evidencePath: string | null
  relatedInvoiceId: number | null
}

export type PaymentReportStatus = 'ChoXacNhan' | 'DaXacNhan' | 'TuChoiXacNhan'

/**
 * Nguồn của lượt thanh toán: `BaoTay` là người thuê tự báo kèm ảnh minh chứng; `CongThanhToan` do hệ thống ghi khi
 * người thuê trả qua cổng thanh toán giả lập, đã ở `DaXacNhan` từ đầu (BR-29, docs/api-design.md mục 9.2).
 */
export type PaymentReportSource = 'BaoTay' | 'CongThanhToan'

/** Một lượt thanh toán của hóa đơn: người thuê tự báo, hoặc trả qua cổng. */
export interface PaymentReport {
  id: number
  source: PaymentReportSource
  reportedAmount: number
  /** `null` với lượt `CongThanhToan`. */
  proofImageUrl: string | null
  reportedAt: string
  status: PaymentReportStatus
  confirmedAmount: number | null
  confirmedAt: string | null
  rejectReason: string | null
  /** Mã giao dịch của lượt `CongThanhToan`; `null` với lượt `BaoTay`. */
  paymentCode: string | null
}

/**
 * Response của `GET /invoices/{id}` (docs/api-design.md mục 9), dùng chung cho hóa đơn định kỳ và hóa đơn
 * thanh lý. Các trường `...Path` chỉ có giá trị với Chủ trọ sở hữu; Người thuê nhận `null`.
 */
export interface InvoiceDetail {
  id: number
  contractId: number
  type: InvoiceType
  /** Ngày thuần `YYYY-MM-DD`. Hóa đơn thanh lý có `periodEnd` là ngày trả phòng thực tế. */
  periodStart: string
  periodEnd: string
  daysCharged: number
  daysInMonth: number
  previousElectricityIndex: number
  currentElectricityIndex: number
  electricityUnitPrice: number
  electricityAmount: number
  previousWaterIndex: number
  currentWaterIndex: number
  waterUnitPrice: number
  waterAmount: number
  rentAmount: number
  serviceFees: { name: string; amount: number }[]
  serviceFeeAmount: number
  totalAmount: number
  paidAmount: number
  status: InvoiceStatus
  issuedAt: string | null
  dueDate: string | null
  settledAt: string | null
  cancelReason: string | null
  electricityMeterPhotoUrl: string | null
  waterMeterPhotoUrl: string | null
  electricityMeterPhotoPath: string | null
  waterMeterPhotoPath: string | null
  lines: InvoiceLine[]
  paymentReports: PaymentReport[]
  paymentQr: PaymentQr | null
  /**
   * `true` khi Người thuê đứng tên trả được phần còn phải trả qua cổng — đúng điều kiện `POST /payments` nhận với
   * `invoiceId`; không phụ thuộc việc Chủ trọ đã khai báo tài khoản nhận tiền (docs/api-design.md mục 9.2).
   */
  gatewayPaymentAvailable: boolean
  /** Bốn trường sau chỉ có với hóa đơn thanh lý. `sentAt` là lần gửi gần nhất — mốc 7 ngày tự chốt. */
  sentAt: string | null
  tenantConfirmedAt: string | null
  changeRequestReason: string | null
  landlordFinalizeNote: string | null
}

/** Dòng điều chỉnh của hóa đơn định kỳ: chỉ `DieuChinhKhac`; số âm là khoản giảm. */
export interface InvoiceAdjustmentLineRequest {
  category: 'DieuChinhKhac'
  description: string
  amount: number
  relatedInvoiceId: number | null
}

/**
 * Body của `POST /contracts/{contractId}/invoices` và `PUT /invoices/{id}` (docs/api-design.md mục 9). Không
 * có chỉ số cũ, kỳ hay số tiền: server tự điền và tự tính. Ảnh gửi `path`; `PUT` ghi đè ảnh bằng đúng giá trị
 * gửi lên, gửi `null` là bỏ ảnh.
 */
export interface PeriodicInvoiceRequest {
  currentElectricityIndex: number
  currentWaterIndex: number
  electricityMeterPhotoPath: string | null
  waterMeterPhotoPath: string | null
  adjustmentLines: InvoiceAdjustmentLineRequest[]
}

/**
 * `GET /contracts/{contractId}/invoices/next-period`: kỳ và chỉ số cũ của hóa đơn định kỳ sắp lập (docs/api-design.md
 * mục 9). Ngày thuần `YYYY-MM-DD`; `daysCharged` nhỏ hơn `daysInMonth` khi kỳ không trọn tháng.
 */
export interface NextInvoicePeriod {
  periodStart: string
  periodEnd: string
  daysCharged: number
  daysInMonth: number
  previousElectricityIndex: number
  previousWaterIndex: number
}

/**
 * `POST /contracts/{contractId}/invoices/preview`: cách tính do server tính thử, không lưu. Cùng tên trường với
 * `InvoiceDetail`; `adjustmentAmount` là tổng các dòng điều chỉnh.
 */
export interface InvoicePreview {
  periodStart: string
  periodEnd: string
  daysCharged: number
  daysInMonth: number
  previousElectricityIndex: number
  currentElectricityIndex: number
  electricityUnitPrice: number
  electricityAmount: number
  previousWaterIndex: number
  currentWaterIndex: number
  waterUnitPrice: number
  waterAmount: number
  rentAmount: number
  serviceFees: { name: string; amount: number }[]
  serviceFeeAmount: number
  adjustmentAmount: number
  totalAmount: number
}

/**
 * Một dòng của `GET /invoices/billing-queue` (docs/api-design.md mục 9, màn L12). Hợp đồng lập được hóa đơn định kỳ
 * hôm nay có kỳ và chỉ số cũ như `next-period`, `draftInvoiceId` là `null`; hợp đồng còn hóa đơn định kỳ nháp có
 * `draftInvoiceId`, sáu trường kỳ và chỉ số cũ là `null`.
 */
export interface BillingQueueItem {
  contractId: number
  roomCode: string
  propertyName: string
  tenantName: string
  electricityUnitPrice: number
  waterUnitPrice: number
  periodStart: string | null
  periodEnd: string | null
  daysCharged: number | null
  daysInMonth: number | null
  previousElectricityIndex: number | null
  previousWaterIndex: number | null
  draftInvoiceId: number | null
}

/** Body của `POST /invoices/{id}/payment-reports`: số đồng nguyên và ảnh minh chứng (`MinhChungThanhToan`). */
export interface ReportPaymentRequest {
  reportedAmount: number
  proofImagePath: string
}
