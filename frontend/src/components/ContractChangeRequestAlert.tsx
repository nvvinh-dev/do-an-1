import { MessageSquareWarning } from 'lucide-react'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import type { ContractDetail } from '@/types/contractTypes'
import { formatDateTime } from '@/utils/formatDateTime'

/**
 * Lý do người thuê yêu cầu sửa lần gần nhất (FR-84), cho Chủ trọ đọc ngay ở L6 — trang chi tiết và form sửa
 * hợp đồng — mà không phải mở thông báo. Chỉ vẽ khi hợp đồng đang `Nhap` và có lý do. Lý do là chữ người thuê
 * gõ nên hiện bằng text thường, giữ xuống dòng. Không kèm câu nhắc gửi lại: trang chi tiết đã có khối "Hợp đồng
 * nháp" nhắc, còn form sửa chỉ có nút Lưu thay đổi.
 */
export default function ContractChangeRequestAlert({ contract }: { contract: ContractDetail }) {
  if (contract.status !== 'Nhap' || !contract.changeRequestReason || !contract.changeRequestedAt) return null

  return (
    <Alert className="border-warning/40">
      <MessageSquareWarning />
      <AlertTitle>Người thuê yêu cầu sửa hợp đồng</AlertTitle>
      <AlertDescription>
        <p className="whitespace-pre-line wrap-anywhere">
          Người thuê yêu cầu sửa lúc {formatDateTime(contract.changeRequestedAt)}: {contract.changeRequestReason}
        </p>
      </AlertDescription>
    </Alert>
  )
}
