import { Spinner } from '@/components/ui/spinner'

/**
 * Vòng xoay giữa màn hình khi file của một route tải lười chưa về: mở thẳng URL của nhóm `/tenant`,
 * `/landlord`, `/admin`, hoặc mở S1, S2 lần đầu. Cùng kiểu vòng xoay `ProtectedRoute` hiện khi đang lấy tài khoản.
 */
export default function PageLoadingFallback() {
  return (
    <div className="flex min-h-svh items-center justify-center">
      <Spinner className="size-6 text-muted-foreground" />
    </div>
  )
}
