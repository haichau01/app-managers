import { useQuery, useQueryClient } from '@tanstack/react-query'
import { usersApi, usersQueryKey } from './usersApi'

/** Danh sách người dùng; trang chi tiết lấy một người từ đây vì máy chủ không có API riêng cho một người. */
export function useUsers() {
  return useQuery({ queryKey: usersQueryKey, queryFn: ({ signal }) => usersApi.list(signal) })
}

/** Ghi xong thì tải lại danh sách để mọi trang thấy dữ liệu mới. */
export function useRefreshUsers() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: usersQueryKey })
}
