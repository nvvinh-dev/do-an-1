import { ShieldAlert } from 'lucide-react'
import { Link } from 'react-router'
import { Button } from '@/components/ui/button'
import type { ComplaintCategory, ComplaintTargetType } from '@/types/complaintTypes'
import {
  getComplaintFormPath,
  getDefaultComplaintCategory,
  type ComplaintFormLocationState,
} from '@/utils/complaintTarget'

interface ComplaintButtonProps {
  targetType: ComplaintTargetType
  targetId: number
  /** Nhãn đối tượng hiện ở đầu form, ghép bằng `getComplaintTargetLabel`. */
  targetLabel: string
  /** **Gửi khiếu nại** (mặc định), **Báo tin sai**, **Báo cáo**, **Xin xem xét lại** theo trang. */
  label?: string
  /** Mặc định chọn theo loại đối tượng; hóa đơn thanh lý truyền Khấu trừ thanh lý. */
  defaultCategory?: ComplaintCategory
  /**
   * Theo các nút cạnh nó: `page` trong `PageHeader` và thẻ hồ sơ (rộng hết hàng trên điện thoại), `sm` ở dòng danh
   * sách Đã chặn.
   */
  size?: 'default' | 'sm' | 'page'
}

/**
 * Nút phụ mở form gửi khiếu nại cho một đối tượng (docs/frontend-screens.md S3). Nhãn đối tượng và loại vi phạm chọn
 * sẵn đi theo `state` điều hướng; form vẫn mở được bằng URL trần. Cỡ gọn như các nút phụ ở đầu trang chi tiết.
 */
export default function ComplaintButton({
  targetType,
  targetId,
  targetLabel,
  label = 'Gửi khiếu nại',
  defaultCategory = getDefaultComplaintCategory(targetType),
  size = 'default',
}: ComplaintButtonProps) {
  const state: ComplaintFormLocationState = { targetLabel, defaultCategory }

  return (
    <Button asChild variant="outline" size={size}>
      <Link to={getComplaintFormPath({ targetType, targetId })} state={state}>
        <ShieldAlert />
        {label}
      </Link>
    </Button>
  )
}
