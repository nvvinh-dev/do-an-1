import { useNavigation } from 'react-router'

/**
 * Thanh mảnh ở mép trên cửa sổ khi đang chuyển sang trang có file chưa tải (route tải lười).
 * Trong lúc đó React Router giữ nguyên trang cũ, nên thanh này cho người dùng biết đã bấm được.
 */
export default function NavigationProgressBar() {
  const navigation = useNavigation()

  if (navigation.state === 'idle') {
    return null
  }

  return (
    <div
      role="progressbar"
      aria-label="Đang tải trang"
      className="fixed inset-x-0 top-0 z-50 h-1 overflow-hidden bg-primary/20"
    >
      <div className="h-full w-full animate-pulse bg-primary" />
    </div>
  )
}
