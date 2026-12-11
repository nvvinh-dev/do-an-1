import { ChevronLeft, Info, ShieldAlert } from 'lucide-react'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router'
import { toast } from 'sonner'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import ImageUploader from '@/components/ImageUploader'
import PageHeader from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Empty, EmptyContent, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from '@/components/ui/empty'
import {
  Field,
  FieldDescription,
  FieldError,
  FieldGroup,
  FieldLabel,
  FieldLegend,
  FieldSet,
} from '@/components/ui/field'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import { Spinner } from '@/components/ui/spinner'
import { Textarea } from '@/components/ui/textarea'
import { useComplaintMutation } from '@/hooks/useComplaintMutation'
import { useCurrentUser } from '@/hooks/useCurrentUser'
import { getApiErrorInfo } from '@/lib/apiError'
import { submitComplaint } from '@/services/complaintService'
import { COMPLAINT_CATEGORIES, type ComplaintCategory } from '@/types/complaintTypes'
import type { UploadedImage } from '@/types/fileTypes'
import { COMPLAINT_CATEGORY_LABELS } from '@/utils/complaintLabels'
import {
  getComplaintTargetLabel,
  getDefaultComplaintCategory,
  isListingAppeal,
  parseComplaintTarget,
  type ComplaintFormLocationState,
  type ComplaintTargetRef,
} from '@/utils/complaintTarget'

// Giới hạn theo docs/api-design.md mục 19; server kiểm tra lại và trả `400`.
const DESCRIPTION_MAX_LENGTH = 2000
const MAX_IMAGES = 5

/**
 * S3 — Gửi khiếu nại (docs/frontend-screens.md mục 4), mở từ nút **Gửi khiếu nại** ở trang đối tượng. Đối tượng nằm
 * trên query của URL; nhãn đối tượng và loại vi phạm chọn sẵn đi theo `state` điều hướng, mở thẳng URL thì chỉ hiện
 * loại và mã. Quyền gửi cho đối tượng do server kiểm tra (`404`).
 */
export default function CreateComplaintPage() {
  const [searchParams] = useSearchParams()
  const location = useLocation()
  const target = parseComplaintTarget(searchParams)
  const state = location.state as ComplaintFormLocationState | null
  const { data: user } = useCurrentUser()

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-col gap-6">
      <BackButton />
      {target ? (
        <>
          <PageHeader
            title="Gửi khiếu nại"
            description={`Đối tượng: ${state?.targetLabel ?? getComplaintTargetLabel(target.targetType, target.targetId)}`}
          />
          <ComplaintForm
            target={target}
            defaultCategory={
              state?.defaultCategory ??
              getDefaultComplaintCategory(target.targetType, {
                isListingAppeal: isListingAppeal(target.targetType, user?.roles),
              })
            }
          />
        </>
      ) : (
        <InvalidTarget />
      )}
    </section>
  )
}

/**
 * Về trang vừa mở form (trang đối tượng). Mở thẳng URL thì không có trang trước trong ứng dụng, nên về danh sách
 * khiếu nại.
 */
function BackButton() {
  const location = useLocation()
  const navigate = useNavigate()
  const hasPreviousPage = location.key !== 'default'

  return hasPreviousPage ? (
    <Button type="button" variant="ghost" size="sm" className="-ml-3 self-start" onClick={() => navigate(-1)}>
      <ChevronLeft />
      Quay lại
    </Button>
  ) : (
    <Button asChild variant="ghost" size="sm" className="-ml-3 self-start">
      <Link to="/complaints">
        <ChevronLeft />
        Khiếu nại của tôi
      </Link>
    </Button>
  )
}

function InvalidTarget() {
  return (
    <Empty className="border">
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <ShieldAlert />
        </EmptyMedia>
        <EmptyTitle>Không xác định được đối tượng khiếu nại</EmptyTitle>
        <EmptyDescription>
          Mở trang của phòng, hợp đồng, hóa đơn, sự cố hoặc hồ sơ ở ghép có vấn đề rồi bấm Gửi khiếu nại.
        </EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Button asChild variant="outline">
          <Link to="/complaints">Khiếu nại của tôi</Link>
        </Button>
      </EmptyContent>
    </Empty>
  )
}

interface ComplaintFormValues {
  category: ComplaintCategory
  description: string
  images: UploadedImage[]
}

interface ComplaintFormProps {
  target: ComplaintTargetRef
  defaultCategory: ComplaintCategory
}

/**
 * Ảnh tải lên `POST /files` với `purpose = AnhKhieuNai` ngay khi chọn; nút gửi khóa trong lúc còn ảnh đang tải để
 * không gửi thiếu `path`. Lỗi hiện ngay trên nút gửi, giữ nguyên dữ liệu đã nhập: `404` (không gửi được cho đối
 * tượng), `409` (đã có khiếu nại đang mở cho đối tượng, kèm liên kết tới danh sách), `422` (ảnh không hợp lệ).
 */
function ComplaintForm({ target, defaultCategory }: ComplaintFormProps) {
  const navigate = useNavigate()
  const { data: user } = useCurrentUser()
  const [isUploading, setIsUploading] = useState(false)
  const submitMutation = useComplaintMutation(submitComplaint)
  // Chủ trọ xin xem xét lại phòng của mình: không có người bị khiếu nại nên không có dòng chú thích.
  const hasAccused = !isListingAppeal(target.targetType, user?.roles)

  const { control, register, handleSubmit, formState } = useForm<ComplaintFormValues>({
    mode: 'onTouched',
    defaultValues: { category: defaultCategory, description: '', images: [] },
  })
  const { errors } = formState

  const onSubmit = handleSubmit((values) => {
    submitMutation.mutate(
      {
        targetType: target.targetType,
        targetId: target.targetId,
        category: values.category,
        description: values.description.trim(),
        imagePaths: values.images.map((image) => image.path),
      },
      {
        onSuccess: (created) => {
          toast.success('Đã gửi khiếu nại tới Admin')
          navigate(`/complaints/${created.id}`, { replace: true })
        },
      },
    )
  })

  const isLocked = submitMutation.isPending
  const isDuplicate = getApiErrorInfo(submitMutation.error).status === 409

  return (
    <form
      noValidate
      onSubmit={onSubmit}
      className="flex flex-col gap-4 rounded-xl border bg-card p-4 text-card-foreground md:p-6"
    >
      <FieldGroup>
        <Field>
          <FieldLabel htmlFor="category">
            Loại vi phạm <span aria-hidden="true">*</span>
          </FieldLabel>
          <NativeSelect id="category" className="w-full" disabled={isLocked} {...register('category')}>
            {COMPLAINT_CATEGORIES.map((category) => (
              <NativeSelectOption key={category} value={category}>
                {COMPLAINT_CATEGORY_LABELS[category]}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </Field>

        <Field data-invalid={errors.description !== undefined}>
          <FieldLabel htmlFor="description">
            Mô tả <span aria-hidden="true">*</span>
          </FieldLabel>
          <Textarea
            id="description"
            rows={6}
            maxLength={DESCRIPTION_MAX_LENGTH}
            placeholder="Chuyện gì đã xảy ra, khi nào, bạn muốn Admin xem xét điều gì."
            disabled={isLocked}
            aria-invalid={errors.description !== undefined}
            {...register('description', {
              validate: (value) => value.trim() !== '' || 'Vui lòng mô tả vấn đề.',
            })}
          />
          <FieldDescription>Tối đa {DESCRIPTION_MAX_LENGTH} ký tự.</FieldDescription>
          <FieldError errors={[errors.description]} />
        </Field>

        <Controller
          name="images"
          control={control}
          render={({ field }) => (
            <FieldSet className="gap-2">
              <FieldLegend variant="label">Ảnh minh chứng</FieldLegend>
              <FieldDescription>Không bắt buộc, tối đa {MAX_IMAGES} ảnh.</FieldDescription>
              <ImageUploader
                purpose="AnhKhieuNai"
                value={field.value}
                onChange={field.onChange}
                maxFiles={MAX_IMAGES}
                disabled={isLocked}
                onUploadingChange={setIsUploading}
              />
            </FieldSet>
          )}
        />
      </FieldGroup>

      {hasAccused && (
        <p className="flex items-start gap-2 text-sm text-muted-foreground">
          <Info className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          Người bị khiếu nại không thấy nội dung và tên bạn.
        </p>
      )}

      <ApiErrorAlert error={submitMutation.error} />
      {/* Tạm mở danh sách không lọc: lựa chọn Đang mở (`?status=open`) cần API nhận `status` lặp lại. */}
      {isDuplicate && (
        <Button asChild variant="outline" className="self-start">
          <Link to="/complaints">Xem khiếu nại của tôi</Link>
        </Button>
      )}

      <div className="flex justify-end">
        <Button type="submit" size="page" disabled={isLocked || isUploading}>
          {isLocked && <Spinner />}
          Gửi khiếu nại
        </Button>
      </div>
    </form>
  )
}
