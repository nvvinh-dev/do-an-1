import { useId, useState } from 'react'
import { toast } from 'sonner'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { Field, FieldDescription, FieldError, FieldLabel } from '@/components/ui/field'
import { Spinner } from '@/components/ui/spinner'
import { Textarea } from '@/components/ui/textarea'
import { useAdminComplaintMutation } from '@/hooks/useAdminComplaintMutation'
import { resolveComplaint } from '@/services/adminComplaintService'
import type { AdminComplaintDetail, ComplaintResolutionAction, ResolveComplaintRequest } from '@/types/complaintTypes'
import { COMPLAINT_ACTION_LABELS } from '@/utils/complaintLabels'
import { getComplaintMeasures, type ComplaintMeasure } from '@/utils/getComplaintMeasures'

const NOTE_MAX_LENGTH = 500

interface ResolveComplaintDialogProps {
  complaint: AdminComplaintDetail
  open: boolean
  onOpenChange: (open: boolean) => void
}

/**
 * Xử lý khiếu nại (AD5, FR-166): bước một nhập kết luận và chọn biện pháp, bước hai liệt kê lại các biện pháp để xác
 * nhận (FR-75). Lỗi `409`, `422` hiện ở bước hai và trang tải lại; bấm Sửa lại thì bước một hiện các biện pháp theo
 * dữ liệu mới, giữ kết luận đã nhập.
 */
export default function ResolveComplaintDialog({ complaint, open, onOpenChange }: ResolveComplaintDialogProps) {
  const resolveMutation = useAdminComplaintMutation((request: ResolveComplaintRequest) =>
    resolveComplaint(complaint.id, request),
  )

  return (
    <AlertDialog open={open} onOpenChange={(nextOpen) => !resolveMutation.isPending && onOpenChange(nextOpen)}>
      <AlertDialogContent className="max-h-[calc(100dvh-2rem)] overflow-y-auto data-[size=default]:sm:max-w-lg">
        {/* Nằm trong `AlertDialogContent` nên bị gỡ khi đóng: mở lại là form trống. */}
        <ResolveBody
          complaint={complaint}
          isPending={resolveMutation.isPending}
          error={resolveMutation.error}
          onSubmit={(request) =>
            resolveMutation.mutate(request, {
              onSuccess: () => {
                onOpenChange(false)
                toast.success('Đã xử lý khiếu nại')
              },
            })
          }
        />
      </AlertDialogContent>
    </AlertDialog>
  )
}

interface ResolveBodyProps {
  complaint: AdminComplaintDetail
  isPending: boolean
  error: unknown
  onSubmit: (request: ResolveComplaintRequest) => void
}

function ResolveBody({ complaint, isPending, error, onSubmit }: ResolveBodyProps) {
  const [step, setStep] = useState<'form' | 'confirm'>('form')
  const [note, setNote] = useState('')
  const [selected, setSelected] = useState<ComplaintResolutionAction[]>([])
  const [showErrors, setShowErrors] = useState(false)
  // `error` còn giữ lỗi của lần gửi trước; chỉ hiện sau khi bấm xác nhận ở lần vào bước hai này.
  const [hasSubmitted, setHasSubmitted] = useState(false)
  // Biện pháp chụp lại lúc sang bước hai: danh sách đang xác nhận không tự đổi khi trang tải lại sau `409`.
  const [confirming, setConfirming] = useState<ComplaintMeasure[]>([])
  const baseId = useId()
  const noteId = `${baseId}-note`

  const measures = getComplaintMeasures(complaint, selected)
  // Trang tải lại sau `409` có thể làm biện pháp đã chọn không còn dùng được: bỏ khỏi danh sách gửi đi.
  const chosen = measures.filter((measure) => measure.disabledReason === null && selected.includes(measure.action))

  const trimmedNote = note.trim()
  const noteError = trimmedNote === '' ? 'Vui lòng ghi kết luận.' : null
  const actionsError = chosen.length === 0 ? 'Chọn ít nhất một biện pháp.' : null

  const toggle = (action: ComplaintResolutionAction, checked: boolean) => {
    const others = chosen.map((measure) => measure.action).filter((value) => value !== action)
    setSelected(checked ? [...others, action] : others)
  }

  if (step === 'confirm') {
    return (
      <>
        <AlertDialogHeader>
          <AlertDialogTitle>Xác nhận xử lý khiếu nại #{complaint.id}</AlertDialogTitle>
          <AlertDialogDescription>
            Khiếu nại chuyển sang Đã xử lý và không mở lại được. Người gửi
            {complaint.accused && ' và người bị khiếu nại'} nhận thông báo kèm kết luận và các biện pháp dưới đây.
          </AlertDialogDescription>
        </AlertDialogHeader>

        <div className="flex flex-col gap-3 text-sm">
          <ul className="flex list-disc flex-col gap-2 pl-5">
            {confirming.map((measure) => (
              <li key={measure.action}>
                <span className="font-semibold">{COMPLAINT_ACTION_LABELS[measure.action]}</span>
                <span className="block text-muted-foreground">{measure.effect}</span>
              </li>
            ))}
          </ul>
          <p className="whitespace-pre-line wrap-anywhere">
            <span className="font-semibold">Kết luận:</span> {trimmedNote}
          </p>
        </div>

        <ApiErrorAlert error={hasSubmitted ? error : null} />

        <AlertDialogFooter>
          <Button type="button" variant="outline" disabled={isPending} onClick={() => setStep('form')}>
            Sửa lại
          </Button>
          <Button
            type="button"
            disabled={isPending}
            onClick={() => {
              setHasSubmitted(true)
              onSubmit({ note: trimmedNote, actions: confirming.map((measure) => measure.action) })
            }}
          >
            {isPending && <Spinner />}
            Xác nhận xử lý
          </Button>
        </AlertDialogFooter>
      </>
    )
  }

  return (
    <form
      noValidate
      className="flex min-w-0 flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault()
        setShowErrors(true)
        if (noteError === null && actionsError === null) {
          setHasSubmitted(false)
          setConfirming(chosen)
          setStep('confirm')
        }
      }}
    >
      <AlertDialogHeader>
        <AlertDialogTitle>Xử lý khiếu nại #{complaint.id}</AlertDialogTitle>
        <AlertDialogDescription>
          Ghi kết luận và chọn biện pháp. Bước sau mới xác nhận, chưa thay đổi gì ngay.
        </AlertDialogDescription>
      </AlertDialogHeader>

      <Field data-invalid={showErrors && noteError !== null}>
        <FieldLabel htmlFor={noteId}>
          Kết luận <span aria-hidden="true">*</span>
        </FieldLabel>
        <Textarea
          id={noteId}
          value={note}
          maxLength={NOTE_MAX_LENGTH}
          onChange={(event) => setNote(event.target.value)}
          aria-invalid={showErrors && noteError !== null}
        />
        <FieldDescription>
          {note.length}/{NOTE_MAX_LENGTH} ký tự
        </FieldDescription>
        {showErrors && noteError && <FieldError>{noteError}</FieldError>}
      </Field>

      <fieldset className="flex min-w-0 flex-col gap-3">
        <legend className="mb-3 text-sm font-medium">
          Biện pháp <span aria-hidden="true">*</span>
        </legend>
        {measures.map((measure) => (
          <MeasureCheckbox
            key={measure.action}
            id={`${baseId}-${measure.action}`}
            measure={measure}
            checked={chosen.includes(measure)}
            onCheckedChange={(checked) => toggle(measure.action, checked)}
          />
        ))}
        {showErrors && actionsError && <FieldError>{actionsError}</FieldError>}
      </fieldset>

      <AlertDialogFooter>
        <AlertDialogCancel type="button">Hủy</AlertDialogCancel>
        <Button type="submit">Tiếp tục</Button>
      </AlertDialogFooter>
    </form>
  )
}

interface MeasureCheckboxProps {
  id: string
  measure: ComplaintMeasure
  checked: boolean
  onCheckedChange: (checked: boolean) => void
}

/** Một biện pháp; không chọn được thì mờ đi và ghi lý do thay cho câu mô tả. */
function MeasureCheckbox({ id, measure, checked, onCheckedChange }: MeasureCheckboxProps) {
  const disabled = measure.disabledReason !== null

  return (
    <div className="flex items-start gap-3">
      <Checkbox
        id={id}
        className="mt-0.5"
        checked={checked}
        disabled={disabled}
        aria-describedby={`${id}-hint`}
        onCheckedChange={(value) => onCheckedChange(value === true)}
      />
      <div className="flex min-w-0 flex-col gap-0.5 text-sm">
        <label htmlFor={id} className={disabled ? 'font-medium text-muted-foreground' : 'font-medium'}>
          {COMPLAINT_ACTION_LABELS[measure.action]}
        </label>
        <span id={`${id}-hint`} className="text-muted-foreground">
          {measure.disabledReason ?? measure.effect}
        </span>
      </div>
    </div>
  )
}
