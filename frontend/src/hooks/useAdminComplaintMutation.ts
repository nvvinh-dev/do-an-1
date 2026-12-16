import { type QueryClient, useMutation, useQueryClient } from '@tanstack/react-query'
import { adminComplaintsQueryKey } from '@/hooks/useAdminComplaintList'
import { adminDashboardQueryKey } from '@/hooks/useAdminDashboard'
import { adminUsersQueryKey } from '@/hooks/useUserList'
import { getApiErrorInfo } from '@/lib/apiError'

/** Dashboard đếm khiếu nại; xử lý khiếu nại còn đổi trạng thái khóa và vai trò của tài khoản. */
function invalidateComplaintQueries(queryClient: QueryClient) {
  return Promise.all(
    [adminComplaintsQueryKey, adminDashboardQueryKey, adminUsersQueryKey].map((queryKey) =>
      queryClient.invalidateQueries({ queryKey }),
    ),
  )
}

/**
 * Mọi thao tác của Admin trên khiếu nại. `409`, `422` nghĩa là khiếu nại, tài khoản hay phòng đã đổi ở nơi khác:
 * cũng tải lại để trang hiện đúng thao tác và biện pháp còn dùng được (docs/frontend-screens.md AD5).
 */
export function useAdminComplaintMutation<TVariables = void, TData = void>(
  mutationFn: (variables: TVariables) => Promise<TData>,
) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn,
    onSuccess: () => invalidateComplaintQueries(queryClient),
    onError: (error) => {
      const { status } = getApiErrorInfo(error)
      if (status === 409 || status === 422) {
        void invalidateComplaintQueries(queryClient)
      }
    },
  })
}
