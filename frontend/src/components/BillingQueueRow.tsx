import { Camera, FilePen } from 'lucide-react'
import { useState } from 'react'
import { Controller, useWatch, type Control } from 'react-hook-form'
import { Link } from 'react-router'
import ImageUploader from '@/components/ImageUploader'
import MoneyText from '@/components/MoneyText'
import UnitInput from '@/components/UnitInput'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { Field, FieldDescription, FieldError, FieldLabel } from '@/components/ui/field'
import { Skeleton } from '@/components/ui/skeleton'
import { useInvoicePreview } from '@/hooks/useInvoicePreview'
import { getApiErrorInfo } from '@/lib/apiError'
import { cn } from '@/lib/utils'
import type { BillingQueueItem } from '@/types/invoiceTypes'
import {
  billingRowKey,
  getBillingPreviewRequest,
  getBillingRow,
  validateBillingMeter,
  type BillingFormValues,
} from '@/utils/billingForm'
import { normalizeMeterIndex, validateMeterIndex } from '@/utils/contractForm'
import { estimateMeterAmount } from '@/utils/estimateMeterAmount'
import { formatDate } from '@/utils/formatDate'
import { formatMeterIndex } from '@/utils/formatMeterIndex'

interface BillingQueueRowProps {
  item: BillingQueueItem
  control: Control<BillingFormValues>
  /** Hóa đơn nháp của dòng: từ danh sách, hoặc vừa lưu ở lượt trước mà danh sách chưa tải lại xong. */
  draftInvoiceId: number | null
  selected: boolean
  onSelectedChange: (selected: boolean) => void
  /** `detail` của lần lưu hoặc phát hành lỗi gần nhất của dòng. */
  error: string | null
  disabled: boolean
  onUploadingChange: (uploading: boolean) => void
  /** Gọi sau mỗi lần sửa ô của dòng, để trang kiểm lại dòng đang báo lỗi. */
  onRowChange: () => void
}

const cellClass = 'align-top max-md:block md:px-3 md:py-3'

/**
 * Một phòng của L12 (docs/frontend-screens.md mục 6). Từ `md` là một hàng của bảng; dưới `md` hàng tự thành thẻ, để
 * mỗi ô nhập chỉ vẽ một lần. Dòng lập được hóa đơn có ô chỉ số, ảnh đồng hồ, tiền điện nước tạm tính và tổng tạm tính
 * do server tính; dòng còn nháp có liên kết xem nháp và ô chọn để phát hành.
 */
export default function BillingQueueRow({
  item,
  control,
  draftInvoiceId,
  selected,
  onSelectedChange,
  error,
  disabled,
  onUploadingChange,
  onRowChange,
}: BillingQueueRowProps) {
  const roomLabel = `Phòng ${item.roomCode}`
  const key = billingRowKey(item.contractId)
  const electricityPhoto = useWatch({ control, name: `rows.${key}.electricityPhoto` })
  const waterPhoto = useWatch({ control, name: `rows.${key}.waterPhoto` })
  const hasPhoto = (electricityPhoto?.length ?? 0) > 0 || (waterPhoto?.length ?? 0) > 0
  // Ảnh đồng hồ tùy chọn và khung tải ảnh cao, nên chỉ mở khi Chủ trọ cần; đã có ảnh thì luôn hiện để còn xóa được.
  const [photosOpen, setPhotosOpen] = useState(false)
  const showPhotos = photosOpen || hasPhoto

  return (
    <tr
      className={cn(
        'max-md:flex max-md:flex-col max-md:gap-4 max-md:rounded-xl max-md:border max-md:bg-card max-md:p-4 max-md:shadow-sm md:border-b',
        error && 'max-md:border-destructive',
      )}
    >
      <td className={cn(cellClass, 'md:min-w-40')}>
        <div className="flex min-w-0 flex-col gap-1 text-sm">
          <span className="text-base font-semibold wrap-anywhere">{roomLabel}</span>
          <span className="text-muted-foreground wrap-anywhere">{item.propertyName}</span>
          <span className="wrap-anywhere">Người thuê: {item.tenantName}</span>
          {draftInvoiceId === null && item.periodStart && item.periodEnd ? (
            <span>
              Kỳ {formatDate(item.periodStart)} – {formatDate(item.periodEnd)}
              {item.daysCharged !== null &&
                item.daysInMonth !== null &&
                item.daysCharged < item.daysInMonth &&
                ` (${item.daysCharged}/${item.daysInMonth} ngày)`}
            </span>
          ) : (
            <>
              <Badge variant="secondary" className="self-start">
                Đã có nháp
              </Badge>
              <label className="mt-1 flex items-center gap-2 font-medium">
                <Checkbox
                  checked={selected}
                  disabled={disabled}
                  onCheckedChange={(checked) => onSelectedChange(checked === true)}
                  aria-label={`Chọn phát hành hóa đơn ${roomLabel}`}
                />
                Chọn để phát hành
              </label>
            </>
          )}
          {error && (
            <p role="alert" className="font-medium text-destructive">
              {error}
            </p>
          )}
          {draftInvoiceId === null && (
            <div className="-ml-3 flex flex-wrap">
              {!hasPhoto && (
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  aria-expanded={photosOpen}
                  onClick={() => setPhotosOpen((open) => !open)}
                >
                  <Camera />
                  {photosOpen ? 'Ẩn ảnh đồng hồ' : 'Thêm ảnh đồng hồ'}
                </Button>
              )}
              <Button asChild variant="ghost" size="sm">
                <Link to={`/landlord/contracts/${item.contractId}/invoices/new`}>
                  <FilePen />
                  Lập trên trang riêng
                </Link>
              </Button>
            </div>
          )}
        </div>
      </td>

      {draftInvoiceId !== null ? (
        <>
          <td colSpan={3} className={cn(cellClass, 'text-sm')}>
            <div className="flex flex-col gap-2 md:flex-row md:items-center md:gap-4">
              <span className="text-muted-foreground">
                Xem lại tổng tiền ở trang hóa đơn nếu cần sửa, rồi chọn để phát hành.
              </span>
              <Button asChild variant="outline" size="sm" className="self-start md:self-auto">
                <Link to={`/landlord/invoices/${draftInvoiceId}`}>Xem nháp</Link>
              </Button>
            </div>
          </td>
        </>
      ) : (
        <>
          {(['electricity', 'water'] as const).map((kind) => (
            <td key={kind} className={cellClass}>
              <MeterCell
                item={item}
                control={control}
                kind={kind}
                showPhoto={showPhotos}
                disabled={disabled}
                onUploadingChange={onUploadingChange}
                onRowChange={onRowChange}
              />
            </td>
          ))}
          <td className={cn(cellClass, 'md:min-w-28')}>
            <RowPreview item={item} control={control} />
          </td>
        </>
      )}
    </tr>
  )
}

const METER_TEXT = {
  electricity: {
    index: 'currentElectricityIndex',
    photo: 'electricityPhoto',
    label: 'Chỉ số điện mới',
    photoLabel: 'Ảnh đồng hồ điện',
    unit: 'kWh',
  },
  water: {
    index: 'currentWaterIndex',
    photo: 'waterPhoto',
    label: 'Chỉ số nước mới',
    photoLabel: 'Ảnh đồng hồ nước',
    unit: 'm³',
  },
} as const

interface MeterCellProps {
  item: BillingQueueItem
  control: Control<BillingFormValues>
  kind: keyof typeof METER_TEXT
  /** Vẽ ô ảnh đồng hồ; ô ẩn thì ảnh đã chọn vẫn giữ trong form. */
  showPhoto: boolean
  disabled: boolean
  onUploadingChange: (uploading: boolean) => void
  onRowChange: () => void
}

/** Ô chỉ số mới của một đồng hồ, chỉ số cũ và tiền tạm tính (chỉ để đối chiếu, mục 1), ảnh đồng hồ tùy chọn. */
function MeterCell({ item, control, kind, showPhoto, disabled, onUploadingChange, onRowChange }: MeterCellProps) {
  const text = METER_TEXT[kind]
  const key = billingRowKey(item.contractId)
  const id = `billing-${kind}-${item.contractId}`
  const previous = kind === 'electricity' ? item.previousElectricityIndex : item.previousWaterIndex
  const unitPrice = kind === 'electricity' ? item.electricityUnitPrice : item.waterUnitPrice
  const current = useWatch({ control, name: `rows.${key}.${text.index}` }) ?? ''
  const isCurrentValid = previous !== null && validateMeterIndex(current) === true
  const used = isCurrentValid ? Number(normalizeMeterIndex(current)) - previous : null
  const estimate = isCurrentValid ? estimateMeterAmount(previous, normalizeMeterIndex(current), unitPrice) : null

  return (
    <div className="flex min-w-0 flex-col gap-3 md:w-40">
      <Controller
        name={`rows.${key}.${text.index}`}
        control={control}
        defaultValue=""
        rules={{
          validate: (value, values) => validateBillingMeter(value, previous, getBillingRow(values, item.contractId)),
        }}
        render={({ field, fieldState }) => (
          <Field data-invalid={fieldState.invalid} className="gap-1.5">
            <FieldLabel htmlFor={id}>{text.label}</FieldLabel>
            <UnitInput
              {...field}
              unit={text.unit}
              id={id}
              inputMode="decimal"
              className="tabular-nums"
              disabled={disabled}
              aria-invalid={fieldState.invalid}
              onChange={(event) => {
                field.onChange(event)
                onRowChange()
              }}
              onBlur={() => {
                const normalized = normalizeMeterIndex(field.value).replace('.', ',')
                if (normalized !== field.value) field.onChange(normalized)
                field.onBlur()
                onRowChange()
              }}
            />
            <FieldDescription className="text-xs">
              {previous !== null && (
                <>
                  Cũ {formatMeterIndex(previous)} {text.unit}
                  {used !== null && used >= 0 && ` · dùng ${formatMeterIndex(used)}`}
                </>
              )}
            </FieldDescription>
            <p aria-live="polite" className="text-xs font-medium">
              {estimate !== null && used !== null && (
                <>
                  Tạm tính <MoneyText amount={estimate} />
                </>
              )}
            </p>
            {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
          </Field>
        )}
      />
      <Controller
        name={`rows.${key}.${text.photo}`}
        control={control}
        defaultValue={[]}
        render={({ field }) => (
          // Ẩn bằng CSS chứ không gỡ ô, để ảnh đang tải dở vẫn báo xong cho trang (nút lưu khóa trong lúc tải).
          <Field className={cn('gap-1.5', !showPhoto && 'hidden')}>
            <FieldLabel className="text-xs text-muted-foreground">{text.photoLabel}</FieldLabel>
            <ImageUploader
              purpose="AnhDongHo"
              value={field.value}
              onChange={(photos) => {
                field.onChange(photos)
                onRowChange()
              }}
              disabled={disabled}
              onUploadingChange={onUploadingChange}
              imageLabel={`${text.photoLabel} phòng ${item.roomCode}`}
              className="[&_ul]:grid-cols-2 md:[&_ul]:grid-cols-2"
            />
          </Field>
        )}
      />
    </div>
  )
}

/** Tổng tạm tính của dòng do server tính (`POST …/invoices/preview`), gọi khi hai chỉ số của dòng hợp lệ. */
function RowPreview({ item, control }: { item: BillingQueueItem; control: Control<BillingFormValues> }) {
  const key = billingRowKey(item.contractId)
  const row = useWatch({ control, name: `rows.${key}` })
  const values = getBillingRow({ rows: { [key]: row } }, item.contractId)
  const preview = useInvoicePreview(item.contractId, getBillingPreviewRequest(values, item))
  const isUpdating = preview.isWaiting || preview.isFetching

  return (
    <div aria-live="polite" aria-busy={isUpdating} className="flex flex-col gap-1 text-sm md:text-right">
      <span className="text-muted-foreground">Tổng tạm tính</span>
      {!preview.hasRequest ? (
        <span className="text-muted-foreground">Nhập đủ hai chỉ số</span>
      ) : preview.isError && !preview.isWaiting ? (
        <span className="text-destructive">{getApiErrorInfo(preview.error).message}</span>
      ) : !preview.data ? (
        <Skeleton className="h-6 w-28 md:self-end" />
      ) : (
        <MoneyText
          amount={preview.data.totalAmount}
          className={cn('text-base font-bold transition-opacity', isUpdating && 'opacity-60')}
        />
      )}
    </div>
  )
}
