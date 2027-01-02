import { useQueryClient } from '@tanstack/react-query'

/** Xoá, khôi phục đổi cả quỹ, báo cáo, nợ, kho nên làm mới mọi dữ liệu đang có, không riêng một màn (mục 4.12). */
export function useRefreshEverything(): () => Promise<void> {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries()
}
