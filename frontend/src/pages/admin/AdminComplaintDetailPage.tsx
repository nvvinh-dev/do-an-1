import { CircleX, Clock, Eye, Gavel, History, Inbox, MessageCircleQuestion } from 'lucide-react'
import { useState } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { toast } from 'sonner'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import BackLink from '@/components/BackLink'
import ComplaintImages from '@/components/ComplaintImages'
import ComplaintTargetSheet from '@/components/ComplaintTargetSheet'
import ConfirmDialog from '@/components/ConfirmDialog'
import DetailCard from '@/components/DetailCard'
import DetailHeader from '@/components/DetailHeader'
import DetailLayout from '@/components/DetailLayout'
import { Fact } from '@/components/FactList'
import ResolveComplaintDialog from '@/components/ResolveComplaintDialog'
import StatusBadge from '@/components/StatusBadge'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useAdminComplaint } from '@/hooks/useAdminComplaint'
import { useAdminComplaintMutation } from '@/hooks/useAdminComplaintMutation'
import { useComplaintTarget } from '@/hooks/useComplaintTarget'
import { isNotFoundError } from '@/lib/apiError'
import NotFoundPage from '@/pages/public/NotFoundPage'
import { acceptComplaint, rejectComplaint, requestComplaintInfo } from '@/services/adminComplaintService'
import type { AdminComplaintDetail, AdminComplaintSupplement, ComplaintParty } from '@/types/complaintTypes'
import { COMPLAINT_ACTION_LABELS, COMPLAINT_CATEGORY_LABELS } from '@/utils/complaintLabels'
import { formatDateTime } from '@/utils/formatDateTime'
import { getUserRoleLabel } from '@/utils/userRoleLabels'

/** `state` mà liên kết ở trang danh sách gửi kèm: query lọc và trang đang xem, để nút quay lại giữ nguyên. */
interface ComplaintDetailLocationState {
  listSearch?: string
}

type OpenDialog = 'accept' | 'requestInfo' | 'reject' | 'resolve' | null

/**
 * AD5 — Chi tiết khiếu nại (docs/frontend-screens.md mục 7): chờ xử lý → tiếp nhận; đang xem xét → xem dữ liệu liên
 * quan, yêu cầu bổ sung, bác bỏ, xử lý; chờ bổ sung → xem dữ liệu liên quan và hạn bổ sung; đã kết thúc → chỉ xem kết
 * quả. Thao tác xong thì ở lại trang, hiện `toast` và tải lại dữ liệu.
 */
export default function AdminComplaintDetailPage() {
  const { id } = useParams()
  const location = useLocation()
  // Mở thẳng bằng đường dẫn thì không có `state`: quay về danh sách theo bộ lọc mặc định.
  const listSearch = (location.state as ComplaintDetailLocationState | null)?.listSearch ?? ''
  // Id không phải số thì server trả 404 như khiếu nại không tồn tại.
  const complaintId = Number(id)
  const complaintQuery = useAdminComplaint(complaintId)

  if (isNotFoundError(complaintQuery.error)) {
    return <NotFoundPage />
  }

  return (
    <section className="flex flex-col gap-6">
      <BackLink to={{ pathname: '/admin/complaints', search: listSearch }}>Khiếu nại</BackLink>

      {complaintQuery.isPending ? (
        <ComplaintDetailSkeleton />
      ) : complaintQuery.isLoadingError ? (
        <ApiErrorAlert error={complaintQuery.error} onRetry={() => void complaintQuery.refetch()} />
      ) : (
        <>
          {/* Lần tải lại lỗi (quay lại tab, tải lại sau `409`) thì giữ nội dung cũ và hộp thoại đang mở, chỉ báo lỗi kèm nút thử lại. */}
          {complaintQuery.isRefetchError && (
            <ApiErrorAlert error={complaintQuery.error} onRetry={() => void complaintQuery.refetch()} />
          )}
          <ComplaintDetailContent key={complaintQuery.data.id} complaint={complaintQuery.data} />
        </>
      )}
    </section>
  )
}

function ComplaintDetailContent({ complaint }: { complaint: AdminComplaintDetail }) {
  const [openDialog, setOpenDialog] = useState<OpenDialog>(null)
  const canViewTarget = complaint.status === 'DangXemXet' || complaint.status === 'ChoBoSung'
  const dialogProps = (dialog: Exclude<OpenDialog, null>) => ({
    complaint,
    open: openDialog === dialog,
    onOpenChange: (open: boolean) => setOpenDialog(open ? dialog : null),
  })

  return (
    <>
      <DetailHeader
        title={`Khiếu nại #${complaint.id}`}
        status={<StatusBadge kind="complaint" status={complaint.status} />}
        subtitle={`${COMPLAINT_CATEGORY_LABELS[complaint.category]} · ${complaint.targetLabel} · gửi ${formatDateTime(complaint.createdAt)}`}
        action={
          complaint.status === 'ChoXuLy' ? (
            <Button type="button" onClick={() => setOpenDialog('accept')}>
              <Inbox />
              Tiếp nhận
            </Button>
          ) : complaint.status === 'DangXemXet' ? (
            <div className="flex flex-wrap gap-2 md:justify-end">
              <Button type="button" variant="outline" onClick={() => setOpenDialog('requestInfo')}>
                <MessageCircleQuestion />
                Yêu cầu bổ sung
              </Button>
              <Button type="button" variant="destructive" onClick={() => setOpenDialog('reject')}>
                <CircleX />
                Bác bỏ
              </Button>
              <Button type="button" onClick={() => setOpenDialog('resolve')}>
                <Gavel />
                Xử lý
              </Button>
            </div>
          ) : null
        }
      />

      {/* Hộp thoại nằm ngoài nút để không bị gỡ theo nút khi `409` tải lại sang trạng thái mới: vẫn mở và hiện `detail`. */}
      <AcceptDialog {...dialogProps('accept')} />
      <RequestInfoDialog {...dialogProps('requestInfo')} />
      <RejectDialog {...dialogProps('reject')} />
      <ResolveComplaintDialog {...dialogProps('resolve')} />

      <DetailLayout
        aside={
          <>
            <PartyCard title="Người gửi" party={complaint.complainant} />
            {complaint.accused ? (
              <PartyCard title="Người bị khiếu nại" party={complaint.accused} />
            ) : (
              <DetailCard title="Người bị khiếu nại" note="Chủ trọ xin xem xét lại tin của mình." />
            )}
          </>
        }
      >
        <ComplaintStatusNotice complaint={complaint} />

        <div className="flex flex-col gap-4 rounded-xl border bg-card p-4 text-card-foreground shadow-sm md:p-6">
          <h2 className="text-lg font-bold">Nội dung</h2>
          <p className="text-sm whitespace-pre-line wrap-anywhere">{complaint.description}</p>
          <ComplaintImages images={complaint.images} altPrefix="Ảnh khiếu nại" />
        </div>

        {complaint.supplements.length > 0 && <SupplementsCard supplements={complaint.supplements} />}

        <RelatedDataCard complaint={complaint} canViewTarget={canViewTarget} />
      </DetailLayout>
    </>
  )
}

/** Hạn bổ sung khi chờ người gửi; kết quả khi đã kết thúc. Hai trạng thái còn lại chỉ có nút ở đầu trang. */
function ComplaintStatusNotice({ complaint }: { complaint: AdminComplaintDetail }) {
  switch (complaint.status) {
    case 'ChoBoSung':
      return (
        <Alert>
          <Clock />
          <AlertTitle>Đang chờ người gửi bổ sung thông tin</AlertTitle>
          {complaint.supplementDeadline && (
            <AlertDescription>
              Hạn bổ sung: {formatDateTime(complaint.supplementDeadline)}. Quá hạn thì khiếu nại tự đóng.
            </AlertDescription>
          )}
        </Alert>
      )

    case 'DaXuLy':
    case 'BacBo':
      return (
        <DetailCard title="Kết quả">
          <Fact label={complaint.status === 'BacBo' ? 'Lý do bác bỏ' : 'Kết luận'}>
            <span className="whitespace-pre-line">{complaint.resolutionNote}</span>
          </Fact>
          {complaint.resolutionActions && (
            <Fact label="Biện pháp">
              {complaint.resolutionActions.map((action) => COMPLAINT_ACTION_LABELS[action]).join(', ')}
            </Fact>
          )}
          {complaint.resolvedBy && <Fact label="Admin kết luận">{complaint.resolvedBy.fullName}</Fact>}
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

function PartyCard({ title, party }: { title: string; party: ComplaintParty }) {
  return (
    <DetailCard title={title} stacked>
      <Fact label="Họ tên">
        {party.fullName} <span className="font-normal text-muted-foreground">(mã {party.id})</span>
      </Fact>
      <Fact label="Email">{party.email}</Fact>
      <Fact label="Vai trò">{getUserRoleLabel(party.role)}</Fact>
      <Fact label="Đang bị khóa">{party.isLocked ? 'Có' : 'Không'}</Fact>
      {party.isListingSuspended !== null && (
        <Fact label="Đang bị cấm đăng tin">{party.isListingSuspended ? 'Có' : 'Không'}</Fact>
      )}
    </DetailCard>
  )
}

/** Các lần yêu cầu bổ sung, theo thứ tự server trả. */
function SupplementsCard({ supplements }: { supplements: AdminComplaintSupplement[] }) {
  return (
    <div className="flex flex-col gap-4 rounded-xl border bg-card p-4 text-card-foreground shadow-sm md:p-6">
      <h2 className="text-lg font-bold">Các lần bổ sung</h2>
      <ol className="flex flex-col divide-y">
        {supplements.map((supplement) => (
          <li key={supplement.id} className="flex flex-col gap-3 py-4 text-sm first:pt-0 last:pb-0">
            <div className="flex flex-col gap-1">
              <p className="text-muted-foreground">
                {supplement.requestedBy.fullName} (Admin) yêu cầu {formatDateTime(supplement.requestedAt)}
              </p>
              <p className="whitespace-pre-line wrap-anywhere">{supplement.requestNote}</p>
            </div>
            {supplement.respondedAt ? (
              <div className="flex flex-col gap-2 border-l-2 pl-3">
                <p className="text-muted-foreground">Người gửi bổ sung {formatDateTime(supplement.respondedAt)}</p>
                <p className="whitespace-pre-line wrap-anywhere">{supplement.responseText}</p>
                <ComplaintImages images={supplement.images} altPrefix="Ảnh bổ sung" />
              </div>
            ) : (
              <p className="border-l-2 pl-3 text-muted-foreground">Người gửi chưa bổ sung.</p>
            )}
          </li>
        ))}
      </ol>
    </div>
  )
}

/**
 * Xem bản ghi liên kết (BR-24) và nhật ký của nó. Chỉ gọi `/target` khi bấm; mỗi lần bấm là một lần đọc mới. Khối vẫn
 * giữ `sheet` đang mở khi khiếu nại vừa kết thúc ở nơi khác, chỉ ẩn nút.
 */
function RelatedDataCard({ complaint, canViewTarget }: { complaint: AdminComplaintDetail; canViewTarget: boolean }) {
  const [open, setOpen] = useState(false)
  const targetMutation = useComplaintTarget(complaint.id)

  const view = () => {
    setOpen(true)
    targetMutation.mutate()
  }

  return (
    <>
      {canViewTarget && (
        <div className="flex flex-col gap-4 rounded-xl border bg-card p-4 text-card-foreground shadow-sm md:p-6">
          <div className="flex flex-col gap-1">
            <h2 className="text-lg font-bold">Dữ liệu liên quan</h2>
            <p className="text-sm text-muted-foreground">Mỗi lần xem được ghi vào nhật ký.</p>
          </div>
          <div className="flex flex-col gap-2 md:flex-row">
            <Button type="button" variant="outline" onClick={view}>
              <Eye />
              Xem dữ liệu liên quan
            </Button>
            <Button asChild variant="outline">
              <Link to={`/admin/audit-logs?entityType=${complaint.targetType}&entityId=${complaint.targetId}`}>
                <History />
                Nhật ký của đối tượng
              </Link>
            </Button>
          </div>
        </div>
      )}
      <ComplaintTargetSheet
        open={open}
        onOpenChange={setOpen}
        targetLabel={complaint.targetLabel}
        target={targetMutation.data}
        error={targetMutation.error}
        onRetry={() => targetMutation.mutate()}
      />
    </>
  )
}

interface ComplaintDialogProps {
  complaint: AdminComplaintDetail
  open: boolean
  onOpenChange: (open: boolean) => void
}

function AcceptDialog({ complaint, open, onOpenChange }: ComplaintDialogProps) {
  const acceptMutation = useAdminComplaintMutation(() => acceptComplaint(complaint.id))

  return (
    <ConfirmDialog
      open={open}
      onOpenChange={onOpenChange}
      title="Tiếp nhận khiếu nại"
      description={
        complaint.accused
          ? 'Khiếu nại chuyển sang Đang xem xét. Người gửi và người bị khiếu nại nhận thông báo; người bị khiếu nại không được biết ai gửi và khiếu nại về việc gì.'
          : 'Khiếu nại chuyển sang Đang xem xét, người gửi nhận thông báo.'
      }
      confirmLabel="Tiếp nhận"
      isPending={acceptMutation.isPending}
      error={acceptMutation.error}
      onConfirm={() =>
        acceptMutation.mutate(undefined, {
          onSuccess: () => {
            onOpenChange(false)
            toast.success('Đã tiếp nhận khiếu nại')
          },
        })
      }
    />
  )
}

function RequestInfoDialog({ complaint, open, onOpenChange }: ComplaintDialogProps) {
  const requestMutation = useAdminComplaintMutation((note: string) => requestComplaintInfo(complaint.id, note))

  return (
    <ConfirmDialog
      open={open}
      onOpenChange={onOpenChange}
      title="Yêu cầu bổ sung thông tin"
      description="Khiếu nại chuyển sang Chờ bổ sung. Người gửi nhận nội dung này và có 7 ngày để bổ sung, quá hạn thì khiếu nại tự đóng."
      confirmLabel="Gửi yêu cầu"
      reason={{
        label: 'Nội dung cần bổ sung',
        required: true,
        maxLength: 1000,
        placeholder: 'Ví dụ: Gửi ảnh phòng lúc nhận phòng có ngày chụp.',
      }}
      isPending={requestMutation.isPending}
      error={requestMutation.error}
      onConfirm={(note) =>
        requestMutation.mutate(note, {
          onSuccess: () => {
            onOpenChange(false)
            toast.success('Đã yêu cầu bổ sung thông tin')
          },
        })
      }
    />
  )
}

function RejectDialog({ complaint, open, onOpenChange }: ComplaintDialogProps) {
  const rejectMutation = useAdminComplaintMutation((reason: string) => rejectComplaint(complaint.id, reason))

  return (
    <ConfirmDialog
      open={open}
      onOpenChange={onOpenChange}
      title="Bác bỏ khiếu nại"
      description={`Khiếu nại đã bác bỏ không mở lại được. Người gửi${complaint.accused ? ' và người bị khiếu nại' : ''} nhận thông báo kèm lý do.`}
      confirmLabel="Bác bỏ"
      destructive
      reason={{ label: 'Lý do bác bỏ', required: true, maxLength: 500 }}
      isPending={rejectMutation.isPending}
      error={rejectMutation.error}
      onConfirm={(reason) =>
        rejectMutation.mutate(reason, {
          onSuccess: () => {
            onOpenChange(false)
            toast.success('Đã bác bỏ khiếu nại')
          },
        })
      }
    />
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
