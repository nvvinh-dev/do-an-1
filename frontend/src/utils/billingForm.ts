import type { DeepPartial } from 'react-hook-form'
import type { UploadedImage } from '@/types/fileTypes'
import type { BillingQueueItem, PeriodicInvoiceRequest } from '@/types/invoiceTypes'
import { normalizeMeterIndex, validateMeterIndex } from '@/utils/contractForm'
import { validateNotBelowPrevious } from '@/utils/settlementForm'

/** Ô nhập của một phòng ở L12: chuỗi người dùng gõ và ảnh đồng hồ tùy chọn. */
export interface BillingRowValues {
  currentElectricityIndex: string
  currentWaterIndex: string
  electricityPhoto: UploadedImage[]
  waterPhoto: UploadedImage[]
}

export function emptyBillingRow(): BillingRowValues {
  return { currentElectricityIndex: '', currentWaterIndex: '', electricityPhoto: [], waterPhoto: [] }
}

/** Giá trị form của L12: mỗi phòng một khóa `c<contractId>` (khóa chữ để React Hook Form không coi là mảng). */
export interface BillingFormValues {
  rows: Record<string, BillingRowValues>
}

export function billingRowKey(contractId: number): string {
  return `c${contractId}`
}

function toPhotos(photos: (DeepPartial<UploadedImage> | undefined)[] | undefined): UploadedImage[] {
  return (photos ?? []).flatMap((photo) =>
    typeof photo?.path === 'string' ? [{ path: photo.path, url: photo.url ?? null }] : [],
  )
}

/** Ô nhập của một phòng lấy từ giá trị form; phòng chưa có trong form (chưa vẽ ô nào) coi như trống. */
export function getBillingRow(values: DeepPartial<BillingFormValues> | undefined, contractId: number): BillingRowValues {
  const row = values?.rows?.[billingRowKey(contractId)]
  return {
    currentElectricityIndex: row?.currentElectricityIndex ?? '',
    currentWaterIndex: row?.currentWaterIndex ?? '',
    electricityPhoto: toPhotos(row?.electricityPhoto),
    waterPhoto: toPhotos(row?.waterPhoto),
  }
}

/**
 * `empty`: chưa nhập gì, bỏ qua khi lưu. `invalid`: nhập dở hoặc sai, báo lỗi tại ô và không gửi. `ready`: đủ hai chỉ
 * số hợp lệ, không nhỏ hơn chỉ số cũ — gửi khi bấm Lưu nháp (docs/frontend-screens.md L12).
 */
export type BillingRowState = 'empty' | 'invalid' | 'ready'

export function isBillingRowEmpty(values: BillingRowValues): boolean {
  return (
    values.currentElectricityIndex.trim() === '' &&
    values.currentWaterIndex.trim() === '' &&
    values.electricityPhoto.length === 0 &&
    values.waterPhoto.length === 0
  )
}

/**
 * Kiểm tra một ô chỉ số của dòng. Dòng chưa nhập gì thì không báo lỗi, vì Chủ trọ chỉ chốt các phòng đã đọc đồng hồ;
 * đã nhập một ô (hoặc đã chọn ảnh) thì ô còn lại bắt buộc. Server vẫn kiểm tra lại (`422`).
 */
export function validateBillingMeter(
  input: string,
  previous: number | null,
  row: BillingRowValues,
): true | string {
  if (isBillingRowEmpty(row)) return true
  const format = validateMeterIndex(input)
  return format === true ? validateNotBelowPrevious(input, previous) : format
}

export function getBillingRowState(values: BillingRowValues, item: BillingQueueItem): BillingRowState {
  if (isBillingRowEmpty(values)) return 'empty'
  const electricity = validateBillingMeter(values.currentElectricityIndex, item.previousElectricityIndex, values)
  const water = validateBillingMeter(values.currentWaterIndex, item.previousWaterIndex, values)
  return electricity === true && water === true ? 'ready' : 'invalid'
}

/** Body `POST /contracts/{id}/invoices` của một dòng đã `ready`. L12 không có dòng điều chỉnh — cần thì lập ở L7. */
export function toBillingInvoiceRequest(values: BillingRowValues): PeriodicInvoiceRequest {
  return {
    currentElectricityIndex: Number(normalizeMeterIndex(values.currentElectricityIndex)),
    currentWaterIndex: Number(normalizeMeterIndex(values.currentWaterIndex)),
    electricityMeterPhotoPath: values.electricityPhoto[0]?.path ?? null,
    waterMeterPhotoPath: values.waterPhoto[0]?.path ?? null,
    adjustmentLines: [],
  }
}

/**
 * Body xem trước tổng tạm tính của dòng, `null` khi dòng chưa đủ để tính. Không gửi ảnh vì xem trước bỏ qua ảnh
 * (api-design mục 9), nhờ vậy tải ảnh xong không làm dòng gọi lại.
 */
export function getBillingPreviewRequest(
  values: BillingRowValues,
  item: BillingQueueItem,
): PeriodicInvoiceRequest | null {
  if (getBillingRowState(values, item) !== 'ready') return null
  return { ...toBillingInvoiceRequest(values), electricityMeterPhotoPath: null, waterMeterPhotoPath: null }
}

/** Câu `toast` sau một lượt lưu nháp hoặc phát hành. */
export function formatBillingBatchSummary(action: 'save' | 'issue', succeeded: number, failed: number): string {
  const done =
    action === 'save' ? `Đã lưu ${succeeded} hóa đơn nháp` : `Đã phát hành ${succeeded} hóa đơn`
  return failed === 0 ? `${done}.` : `${done}, ${failed} phòng lỗi — xem lý do tại từng dòng.`
}
