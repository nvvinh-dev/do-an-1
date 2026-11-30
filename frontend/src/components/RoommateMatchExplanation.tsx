import { useQueryClient } from '@tanstack/react-query'
import { Sparkles } from 'lucide-react'
import { useEffect, useState } from 'react'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { roommateQueryKey } from '@/hooks/useMyRoommateProfile'
import { useRoommateMatchExplanation } from '@/hooks/useRoommateMatchExplanation'
import { getApiErrorInfo } from '@/lib/apiError'

interface RoommateMatchExplanationProps {
  profileId: number
}

/**
 * Nút "Vì sao phù hợp?" và đoạn giải thích của một ứng viên (T8). Giải thích chỉ để tham khảo, không đổi
 * điểm; điểm luôn hiện đủ dù phần này lỗi (FR-120, BR-20).
 *
 * - `409` (người gọi vừa có hợp đồng Đang hiệu lực, vừa xóa hồ sơ, hoặc hai hồ sơ không còn qua lọc cứng —
 *   docs/api-design.md mục 15): hiện `detail` thay cho đoạn giải thích và tải lại dữ liệu ở ghép, vì trạng
 *   thái đã đổi ở nơi khác (docs/frontend-screens.md mục 1).
 * - `429`: hiện `detail` kèm thời gian chờ và nút "Thử lại".
 * - `503` (AI lỗi, hết hạn mức) và lỗi khác: ẩn cả phần giải thích.
 */
export default function RoommateMatchExplanation({ profileId }: RoommateMatchExplanationProps) {
  const [requested, setRequested] = useState(false)
  const query = useRoommateMatchExplanation(profileId, requested)
  const queryClient = useQueryClient()
  const errorStatus = query.isError ? getApiErrorInfo(query.error).status : null

  useEffect(() => {
    if (errorStatus === 409) {
      void queryClient.invalidateQueries({ queryKey: roommateQueryKey })
    }
  }, [errorStatus, queryClient])

  if (query.isError) {
    if (errorStatus === 429) {
      // Hết thời gian chờ thì bấm lại được mà không phải tải lại trang.
      return (
        <div className="flex flex-col gap-2">
          <ApiErrorAlert error={query.error} />
          <Button type="button" variant="outline" size="sm" className="self-start" onClick={() => void query.refetch()}>
            Thử lại
          </Button>
        </div>
      )
    }
    return errorStatus === 409 ? <ApiErrorAlert error={query.error} /> : null
  }

  if (!requested) {
    return (
      <Button type="button" variant="ghost" size="sm" className="self-start" onClick={() => setRequested(true)}>
        <Sparkles />
        Vì sao phù hợp?
      </Button>
    )
  }

  if (query.isPending) {
    return (
      <div aria-busy="true" aria-label="Đang tải giải thích" className="flex flex-col gap-2">
        <Skeleton className="h-4 w-full" />
        <Skeleton className="h-4 w-2/3" />
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-1 rounded-lg bg-muted p-3 text-sm">
      <p className="whitespace-pre-line wrap-anywhere">{query.data.explanation}</p>
      <p className="text-xs text-muted-foreground">Giải thích mang tính tham khảo; điểm do hệ thống tính theo công thức cố định.</p>
    </div>
  )
}
