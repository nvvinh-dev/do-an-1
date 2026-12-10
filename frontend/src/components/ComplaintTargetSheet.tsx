import type { ReactNode } from 'react'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import ContractTerms from '@/components/ContractTerms'
import DetailCard from '@/components/DetailCard'
import { Fact } from '@/components/FactList'
import InvoiceBreakdown from '@/components/InvoiceBreakdown'
import InvoicePaymentSummary from '@/components/InvoicePaymentSummary'
import MaintenanceRequestImages from '@/components/MaintenanceRequestImages'
import MoneyText from '@/components/MoneyText'
import PartyText from '@/components/PartyText'
import PaymentReportList from '@/components/PaymentReportList'
import PhotoGrid from '@/components/PhotoGrid'
import RoomFacts from '@/components/RoomFacts'
import RoommateProfileFacts from '@/components/RoommateProfileFacts'
import SettlementInvoiceSummary from '@/components/SettlementInvoiceSummary'
import StatusBadge from '@/components/StatusBadge'
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from '@/components/ui/sheet'
import { Skeleton } from '@/components/ui/skeleton'
import type { ComplaintTarget } from '@/types/complaintTypes'
import type { ContractDetail } from '@/types/contractTypes'
import type { InvoiceDetail } from '@/types/invoiceTypes'
import type { MaintenanceRequestDetail } from '@/types/maintenanceRequestTypes'
import type { RoomDetail } from '@/types/roomTypes'
import { formatDate } from '@/utils/formatDate'
import { formatDateTime } from '@/utils/formatDateTime'
import { getInvoiceDisplayStatus } from '@/utils/getInvoiceDisplayStatus'
import { getInvoiceTypeLabel } from '@/utils/invoiceTypeLabels'
import { getMaintenanceUrgencyLabel } from '@/utils/maintenanceUrgencyLabels'
import { getPaymentMethodLabel } from '@/utils/paymentMethodLabels'

interface ComplaintTargetSheetProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  /** Đối tượng bằng chữ do server ghép (`targetLabel`). */
  targetLabel: string
  target: ComplaintTarget | undefined
  error: unknown
  onRetry: () => void
}

/**
 * Dữ liệu liên quan của khiếu nại (AD5, BR-24), chỉ đọc: dùng lại phần hiển thị của trang chi tiết tương ứng, không
 * có nút thao tác và không có liên kết sang màn của Chủ trọ, Người thuê vì Admin không mở được.
 */
export default function ComplaintTargetSheet({
  open,
  onOpenChange,
  targetLabel,
  target,
  error,
  onRetry,
}: ComplaintTargetSheetProps) {
  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="right" className="gap-0 overflow-y-auto data-[side=right]:w-full data-[side=right]:sm:max-w-2xl">
        <SheetHeader className="pr-12">
          <SheetTitle>Dữ liệu liên quan</SheetTitle>
          <SheetDescription className="wrap-anywhere">{targetLabel}</SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-4 px-4 pb-6">
          {target ? (
            <TargetContent target={target} />
          ) : error ? (
            <ApiErrorAlert error={error} onRetry={onRetry} />
          ) : (
            <div className="flex flex-col gap-4" aria-busy="true">
              <Skeleton className="h-40 rounded-xl" />
              <Skeleton className="h-64 rounded-xl" />
            </div>
          )}
        </div>
      </SheetContent>
    </Sheet>
  )
}

function TargetContent({ target }: { target: ComplaintTarget }) {
  if (target.targetType === 'RoommateProfile' && !target.roommateProfile) {
    return <p className="text-sm text-muted-foreground">Hồ sơ ở ghép này đã bị chủ hồ sơ xóa.</p>
  }

  return (
    <>
      {target.room && <RoomTarget room={target.room} />}
      {target.invoice && <InvoiceTarget invoice={target.invoice} />}
      {target.maintenanceRequest && <MaintenanceRequestTarget maintenanceRequest={target.maintenanceRequest} />}
      {target.contract && <ContractTarget contract={target.contract} />}
      {target.roommateProfile && (
        <Card title="Hồ sơ ở ghép">
          <RoommateProfileFacts profile={target.roommateProfile} />
          <p className="text-sm text-muted-foreground">Cập nhật {formatDateTime(target.roommateProfile.updatedAt)}</p>
        </Card>
      )}
    </>
  )
}

function Card({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-4 rounded-xl border bg-card p-4 text-card-foreground shadow-sm md:p-6">
      <h2 className="text-lg font-bold">{title}</h2>
      {children}
    </div>
  )
}

function RoomTarget({ room }: { room: RoomDetail }) {
  return (
    <>
      <DetailCard title={`Phòng ${room.code}`}>
        <Fact label="Khu trọ">{room.propertyName}</Fact>
        <Fact label="Hiển thị tin">
          <StatusBadge kind="roomVisibility" status={room.visibilityStatus} />
        </Fact>
        <Fact label="Khai thác">
          <StatusBadge kind="roomOccupancy" status={room.occupancyStatus} />
        </Fact>
      </DetailCard>
      <RoomFacts room={room} />
      <Card title="Ảnh phòng">
        {/* Admin nhận `path` là `null` nên dùng URL làm khóa của ảnh. */}
        <PhotoGrid
          images={room.images.map(({ url }) => ({ path: url, url }))}
          altPrefix={`Ảnh phòng ${room.code}`}
          missingText="Chưa có ảnh phòng."
        />
      </Card>
    </>
  )
}

function InvoiceTarget({ invoice }: { invoice: InvoiceDetail }) {
  return (
    <>
      <DetailCard title={`${getInvoiceTypeLabel(invoice.type)} #${invoice.id}`}>
        <Fact label="Trạng thái">
          <StatusBadge kind="invoice" status={getInvoiceDisplayStatus(invoice)} />
        </Fact>
        {invoice.sentAt && <Fact label="Gửi người thuê lúc">{formatDateTime(invoice.sentAt)}</Fact>}
        {invoice.tenantConfirmedAt && (
          <Fact label="Người thuê đồng ý lúc">{formatDateTime(invoice.tenantConfirmedAt)}</Fact>
        )}
        {invoice.changeRequestReason && (
          <Fact label="Lý do người thuê yêu cầu sửa">
            <span className="whitespace-pre-line">{invoice.changeRequestReason}</span>
          </Fact>
        )}
        {invoice.landlordFinalizeNote && (
          <Fact label="Chủ trọ tự chốt">
            <span className="whitespace-pre-line">{invoice.landlordFinalizeNote}</span>
          </Fact>
        )}
      </DetailCard>
      {invoice.type === 'ThanhLy' ? (
        <SettlementInvoiceSummary invoice={invoice} />
      ) : (
        <>
          <InvoicePaymentSummary invoice={invoice} />
          <InvoiceBreakdown invoice={invoice} />
        </>
      )}
      <PaymentReportList reports={invoice.paymentReports} />
    </>
  )
}

function MaintenanceRequestTarget({ maintenanceRequest }: { maintenanceRequest: MaintenanceRequestDetail }) {
  return (
    <>
      <DetailCard title={`Sự cố #${maintenanceRequest.id}`}>
        <Fact label="Tiêu đề">{maintenanceRequest.title}</Fact>
        <Fact label="Trạng thái">
          <StatusBadge kind="maintenanceRequest" status={maintenanceRequest.status} />
        </Fact>
        <Fact label="Mức khẩn cấp">{getMaintenanceUrgencyLabel(maintenanceRequest.urgency)}</Fact>
        <Fact label="Mô tả">
          <span className="font-normal whitespace-pre-line">{maintenanceRequest.description}</span>
        </Fact>
        <Fact label="Ngày gửi">{formatDateTime(maintenanceRequest.createdAt)}</Fact>
        {maintenanceRequest.acceptedAt && (
          <Fact label="Ngày tiếp nhận">{formatDateTime(maintenanceRequest.acceptedAt)}</Fact>
        )}
        {maintenanceRequest.expectedCompletionDate && (
          <Fact label="Dự kiến sửa xong">{formatDate(maintenanceRequest.expectedCompletionDate)}</Fact>
        )}
        {maintenanceRequest.completedAt && (
          <Fact label="Báo sửa xong">{formatDateTime(maintenanceRequest.completedAt)}</Fact>
        )}
        {maintenanceRequest.notFixedReason && (
          <Fact label="Người thuê báo chưa đạt">
            <span className="whitespace-pre-line">{maintenanceRequest.notFixedReason}</span>
          </Fact>
        )}
        {maintenanceRequest.rejectionReason && (
          <Fact label="Lý do từ chối">
            <span className="whitespace-pre-line">{maintenanceRequest.rejectionReason}</span>
          </Fact>
        )}
        {maintenanceRequest.estimatedCompensation !== null && (
          <Fact label="Bồi thường dự kiến">
            <MoneyText amount={maintenanceRequest.estimatedCompensation} />
          </Fact>
        )}
        {maintenanceRequest.closedAt && (
          <Fact label="Ngày đóng">
            {formatDateTime(maintenanceRequest.closedAt)}
            {maintenanceRequest.isAutoClosed && ' · Hệ thống tự đóng'}
          </Fact>
        )}
        {maintenanceRequest.cancelledAt && (
          <Fact label="Ngày hủy">{formatDateTime(maintenanceRequest.cancelledAt)}</Fact>
        )}
      </DetailCard>
      <MaintenanceRequestImages images={maintenanceRequest.images} />
    </>
  )
}

function ContractTarget({ contract }: { contract: ContractDetail }) {
  return (
    <>
      <DetailCard title={`Hợp đồng #${contract.id}`}>
        <Fact label="Trạng thái">
          <StatusBadge kind="contract" status={contract.status} />
        </Fact>
        <Fact label="Người thuê">
          <PartyText party={contract.tenant} />
        </Fact>
        <Fact label="Chủ trọ">
          <PartyText party={contract.landlord} />
        </Fact>
        <Fact label="Giá thuê">
          <MoneyText amount={contract.rentPrice} /> / tháng
        </Fact>
        <Fact label="Tiền cọc">
          <MoneyText amount={contract.depositAmount} />
        </Fact>
        <Fact label="Thời hạn">
          {formatDate(contract.startDate)} – {formatDate(contract.endDate)}
        </Fact>
        {contract.moveOutNotice && (
          <>
            <Fact label="Thông báo trả phòng">
              {contract.moveOutNotice.noticeBy === 'Landlord' ? 'Chủ trọ' : 'Người thuê'} gửi{' '}
              {formatDate(contract.moveOutNotice.noticeAt)}, dự kiến trả phòng{' '}
              {formatDate(contract.moveOutNotice.expectedMoveOutDate)}
            </Fact>
            <Fact label="Lý do trả phòng">
              <span className="whitespace-pre-line">{contract.moveOutNotice.reason}</span>
            </Fact>
          </>
        )}
        {contract.cancelReason && (
          <Fact label="Lý do hủy">
            <span className="whitespace-pre-line">{contract.cancelReason}</span>
          </Fact>
        )}
        {contract.cancelledAt && <Fact label="Ngày hủy">{formatDateTime(contract.cancelledAt)}</Fact>}
        {contract.depositRefund ? (
          <Fact label="Hoàn cọc">
            <MoneyText amount={contract.depositRefund.amount} /> · {getPaymentMethodLabel(contract.depositRefund.method)}{' '}
            · {formatDateTime(contract.depositRefund.refundedAt)}
          </Fact>
        ) : (
          contract.depositRefundPending && <Fact label="Hoàn cọc">Chủ trọ chưa ghi nhận hoàn cọc</Fact>
        )}
        {contract.terminatedAt && <Fact label="Kết thúc">{formatDateTime(contract.terminatedAt)}</Fact>}
      </DetailCard>
      <ContractTerms contract={contract} />
    </>
  )
}
