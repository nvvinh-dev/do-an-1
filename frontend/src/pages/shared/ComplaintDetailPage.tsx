import { Clock, Hourglass, Send } from 'lucide-react'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { useLocation, useParams } from 'react-router'
import { toast } from 'sonner'
import ActionPanel from '@/components/ActionPanel'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import BackLink from '@/components/BackLink'
import ComplaintImages from '@/components/ComplaintImages'
import DetailCard from '@/components/DetailCard'
import DetailHeader from '@/components/DetailHeader'
import DetailLayout from '@/components/DetailLayout'
import { Fact } from '@/components/FactList'
import ImageUploader from '@/components/ImageUploader'
import StatusBadge from '@/components/StatusBadge'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Field, FieldDescription, FieldError, FieldLabel, FieldLegend, FieldSet } from '@/components/ui/field'
import { Skeleton } from '@/components/ui/skeleton'
import { Spinner } from '@/components/ui/spinner'
import { Textarea } from '@/components/ui/textarea'
import { useComplaint } from '@/hooks/useComplaint'
import { useComplaintMutation } from '@/hooks/useComplaintMutation'
import { isNotFoundError } from '@/lib/apiError'
import NotFoundPage from '@/pages/public/NotFoundPage'
import { supplementComplaint } from '@/services/complaintService'
import type { ComplaintDetail, ComplaintSupplement, SupplementComplaintRequest } from '@/types/complaintTypes'
import type { UploadedImage } from '@/types/fileTypes'
import { COMPLAINT_ACTION_LABELS, COMPLAINT_CATEGORY_LABELS } from '@/utils/complaintLabels'
import { formatDateTime } from '@/utils/formatDateTime'

// Giới hạn theo docs/api-design.md mục 19; server kiểm tra lại và trả `400`.
const RESPONSE_MAX_LENGTH = 2000
const MAX_IMAGES = 5

/** `state` mà liên kết ở trang danh sách gửi kèm: query lọc và trang đang xem, để nút quay lại giữ nguyên. */
interface ComplaintDetailLocationState {
  listSearch?: string
}

/**
 * S3 — Chi tiết khiếu nại của người gửi (docs/frontend-screens.md mục 4): nội dung, ảnh, các lần Admin yêu cầu bổ
 * sung và phần mình đã bổ sung. Chờ bổ sung thì có khối Bổ sung thông tin ở đầu cột chính; đã kết thúc thì có khối Kết
 * quả. Không có nút sửa hay rút khiếu nại (FR-156).
 */
export default function ComplaintDetailPage() {
  const { id } = useParams()
  const location = useLocation()
  // Mở thẳng bằng đường dẫn (từ thông báo) thì không có `state`: quay về danh sách không lọc.
  const listSearch = (location.state as ComplaintDetailLocationState | null)?.listSearch ?? ''
  // Id không phải số thì server trả 404 như khiếu nại không tồn tại.
  const complaintQuery = useComplaint(Number(id))

  if (isNotFoundError(complaintQuery.error)) {
    return <NotFoundPage />
  }

  return (
    <section className="flex flex-col gap-6">
      <BackLink to={{ pathname: '/complaints', search: listSearch }}>Khiếu nại của tôi</BackLink>

      {complaintQuery.isPending ? (
        <ComplaintDetailSkeleton />
      ) : complaintQuery.isLoadingError ? (
        <ApiErrorAlert error={complaintQuery.error} onRetry={() => void complaintQuery.refetch()} />
      ) : (
        <>
          {/* Lần tải lại lỗi (quay lại tab, tải lại sau `409`) thì giữ nội dung cũ và phần đang nhập, chỉ báo lỗi kèm nút thử lại. */}
          {complaintQuery.isRefetchError && (
            <ApiErrorAlert error={complaintQuery.error} onRetry={() => void complaintQuery.refetch()} />
          )}
          <ComplaintDetailContent key={complaintQuery.data.id} complaint={complaintQuery.data} />
        </>
      )}
    </section>
  )
}

function ComplaintDetailContent({ complaint }: { complaint: ComplaintDetail }) {
  // Giữ ở đây, không ở trong khối bổ sung: `409` (Admin vừa bác bỏ, hệ thống vừa đóng) làm trang tải lại sang trạng
  // thái khác và khối bổ sung biến mất, nhưng `detail` vẫn phải hiện.
  const supplementMutation = useComplaintMutation((request: SupplementComplaintRequest) =>
    supplementComplaint(complaint.id, request),
  )
  const isAwaitingSupplement = complaint.status === 'ChoBoSung'

  return (
    <>
      <DetailHeader
        title={`Khiếu nại #${complaint.id}`}
        status={<StatusBadge kind="complaint" status={complaint.status} />}
        subtitle={`${COMPLAINT_CATEGORY_LABELS[complaint.category]} · ${complaint.targetLabel} · gửi ${formatDateTime(complaint.createdAt)}`}
      />

      <DetailLayout aside={<ComplaintInfoCard complaint={complaint} />}>
        {isAwaitingSupplement ? (
          <SupplementPanel complaint={complaint} mutation={supplementMutation} />
        ) : (
          <>
            <ApiErrorAlert error={supplementMutation.error} />
            <ComplaintStatusNotice complaint={complaint} />
          </>
        )}

        <div className="flex flex-col gap-4 rounded-xl border bg-card p-4 text-card-foreground shadow-sm md:p-6">
          <h2 className="text-lg font-bold">Nội dung</h2>
          <p className="text-sm whitespace-pre-line wrap-anywhere">{complaint.description}</p>
          <ComplaintImages images={complaint.images} altPrefix="Ảnh khiếu nại" />
        </div>

        {complaint.supplements.length > 0 && (
          <SupplementsCard supplements={complaint.supplements} isAwaitingSupplement={isAwaitingSupplement} />
        )}
      </DetailLayout>
    </>
  )
}

/** Thông tin chính ở cột phụ; Admin không có tên ở đây (docs/api-design.md mục 19). */
function ComplaintInfoCard({ complaint }: { complaint: ComplaintDetail }) {
  return (
    <DetailCard title="Thông tin khiếu nại" stacked>
      <Fact label="Loại vi phạm">{COMPLAINT_CATEGORY_LABELS[complaint.category]}</Fact>
      <Fact label="Đối tượng">
        <span className="wrap-anywhere">{complaint.targetLabel}</span>
      </Fact>
      <Fact label="Gửi lúc">{formatDateTime(complaint.createdAt)}</Fact>
      {complaint.acceptedAt && <Fact label="Admin tiếp nhận lúc">{formatDateTime(complaint.acceptedAt)}</Fact>}
    </DetailCard>
  )
}

/** Chờ Admin thì thanh thông tin; đã kết thúc thì khối Kết quả. `ChoBoSung` có khối bổ sung riêng. */
function ComplaintStatusNotice({ complaint }: { complaint: ComplaintDetail }) {
  switch (complaint.status) {
    case 'ChoXuLy':
      return (
        <Alert>
          <Hourglass />
          <AlertTitle>Đang chờ Admin tiếp nhận</AlertTitle>
          <AlertDescription>Bạn sẽ nhận thông báo khi Admin tiếp nhận hoặc cần bạn bổ sung thông tin.</AlertDescription>
        </Alert>
      )

    case 'DangXemXet':
      return (
        <Alert>
          <Clock />
          <AlertTitle>Admin đang xem xét khiếu nại</AlertTitle>
          <AlertDescription>Bạn sẽ nhận thông báo khi có kết quả hoặc khi Admin cần thêm thông tin.</AlertDescription>
        </Alert>
      )

    case 'DaXuLy':
    case 'BacBo':
      return (
        <DetailCard title="Kết quả">
          <Fact label={complaint.status === 'BacBo' ? 'Lý do bác bỏ' : 'Kết luận'}>
            <span className="whitespace-pre-line wrap-anywhere">{complaint.resolutionNote}</span>
          </Fact>
          {complaint.resolutionActions && (
            <Fact label="Biện pháp">
              {complaint.resolutionActions.map((action) => COMPLAINT_ACTION_LABELS[action]).join(', ')}
            </Fact>
          )}
          {complaint.resolvedAt && <Fact label="Kết luận lúc">{formatDateTime(complaint.resolvedAt)}</Fact>}
        </DetailCard>
      )

    case 'DaDong':
      return (
        <DetailCard title="Kết quả">
          <Fact label="Kết luận">Đã đóng vì quá hạn bổ sung</Fact>
          {complaint.closedAt && <Fact label="Đóng lúc">{formatDateTime(complaint.closedAt)}</Fact>}
        </DetailCard>
      )

    default:
      return null
  }
}

interface SupplementFormValues {
  responseText: string
  images: UploadedImage[]
}

interface SupplementPanelProps {
  complaint: ComplaintDetail
  mutation: ReturnType<typeof useComplaintMutation<SupplementComplaintRequest>>
}

/**
 * Khối Bổ sung thông tin ở đầu cột chính khi `ChoBoSung`: nội dung Admin yêu cầu, hạn bổ sung theo giờ Việt Nam, ô
 * nội dung và ảnh. Gửi xong khiếu nại về Đang xem xét, trang tải lại và khối biến mất. `409` (đã quá hạn, Admin vừa
 * đổi trạng thái) hiện `detail`, trang tải lại.
 */
function SupplementPanel({ complaint, mutation }: SupplementPanelProps) {
  const [isUploading, setIsUploading] = useState(false)
  const pending = complaint.supplements.find((supplement) => supplement.respondedAt === null)

  const { control, register, handleSubmit, formState } = useForm<SupplementFormValues>({
    mode: 'onTouched',
    defaultValues: { responseText: '', images: [] },
  })
  const { errors } = formState

  const onSubmit = handleSubmit((values) => {
    mutation.mutate(
      { responseText: values.responseText.trim(), imagePaths: values.images.map((image) => image.path) },
      { onSuccess: () => toast.success('Đã gửi bổ sung cho Admin') },
    )
  })

  const isLocked = mutation.isPending

  return (
    <ActionPanel
      title="Bổ sung thông tin"
      actions={
        <form noValidate onSubmit={onSubmit} className="flex w-full flex-col gap-4">
          <Field data-invalid={errors.responseText !== undefined}>
            <FieldLabel htmlFor="responseText">
              Nội dung bổ sung <span aria-hidden="true">*</span>
            </FieldLabel>
            <Textarea
              id="responseText"
              rows={4}
              maxLength={RESPONSE_MAX_LENGTH}
              className="bg-card"
              disabled={isLocked}
              aria-invalid={errors.responseText !== undefined}
              {...register('responseText', {
                validate: (value) => value.trim() !== '' || 'Vui lòng nhập nội dung bổ sung.',
              })}
            />
            <FieldError errors={[errors.responseText]} />
          </Field>

          <Controller
            name="images"
            control={control}
            render={({ field }) => (
              <FieldSet className="gap-2">
                <FieldLegend variant="label">Ảnh bổ sung</FieldLegend>
                <FieldDescription>Không bắt buộc, tối đa {MAX_IMAGES} ảnh.</FieldDescription>
                <ImageUploader
                  purpose="AnhKhieuNai"
                  value={field.value}
                  onChange={field.onChange}
                  maxFiles={MAX_IMAGES}
                  imageLabel="Ảnh bổ sung"
                  disabled={isLocked}
                  onUploadingChange={setIsUploading}
                />
              </FieldSet>
            )}
          />

          <ApiErrorAlert error={mutation.error} />

          <Button type="submit" size="page" className="md:self-end" disabled={isLocked || isUploading}>
            {isLocked ? <Spinner /> : <Send />}
            Gửi bổ sung
          </Button>
        </form>
      }
    >
      {pending && (
        <p className="whitespace-pre-line text-foreground wrap-anywhere">Admin yêu cầu: {pending.requestNote}</p>
      )}
      {complaint.supplementDeadline && (
        <p>Hạn bổ sung: {formatDateTime(complaint.supplementDeadline)}. Quá hạn thì khiếu nại tự đóng.</p>
      )}
    </ActionPanel>
  )
}

interface SupplementsCardProps {
  supplements: ComplaintSupplement[]
  isAwaitingSupplement: boolean
}

/** Các lần Admin yêu cầu bổ sung theo thứ tự server trả (cũ trước), mỗi lần kèm phần mình đã bổ sung. */
function SupplementsCard({ supplements, isAwaitingSupplement }: SupplementsCardProps) {
  return (
    <div className="flex flex-col gap-4 rounded-xl border bg-card p-4 text-card-foreground shadow-sm md:p-6">
      <h2 className="text-lg font-bold">Các lần bổ sung</h2>
      <ol className="flex flex-col divide-y">
        {supplements.map((supplement) => (
          <li key={supplement.id} className="flex flex-col gap-3 py-4 text-sm first:pt-0 last:pb-0">
            <div className="flex flex-col gap-1">
              <p className="text-muted-foreground">Admin yêu cầu {formatDateTime(supplement.requestedAt)}</p>
              <p className="whitespace-pre-line wrap-anywhere">{supplement.requestNote}</p>
            </div>
            {supplement.respondedAt ? (
              <div className="flex flex-col gap-2 border-l-2 pl-3">
                <p className="text-muted-foreground">Bạn bổ sung {formatDateTime(supplement.respondedAt)}</p>
                <p className="whitespace-pre-line wrap-anywhere">{supplement.responseText}</p>
                <ComplaintImages images={supplement.images} altPrefix="Ảnh bổ sung" />
              </div>
            ) : (
              <p className="border-l-2 pl-3 text-muted-foreground">
                {isAwaitingSupplement ? 'Đang chờ bạn bổ sung.' : 'Bạn chưa bổ sung.'}
              </p>
            )}
          </li>
        ))}
      </ol>
    </div>
  )
}

function ComplaintDetailSkeleton() {
  return (
    <div className="flex flex-col gap-6" aria-busy="true">
      <div className="flex flex-col gap-2">
        <Skeleton className="h-8 w-64 max-w-full" />
        <Skeleton className="h-4 w-48 max-w-full" />
      </div>
      <Skeleton className="h-40 w-full" />
      <Skeleton className="h-64 w-full" />
    </div>
  )
}
