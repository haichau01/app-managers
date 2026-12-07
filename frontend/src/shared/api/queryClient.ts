import { QueryClient } from '@tanstack/react-query'

/**
 * Dữ liệu máy chủ chỉ giữ trong bộ nhớ (mục 8 thiết kế source base); mỗi lần đăng nhập tạo mới để không còn dữ liệu người trước.
 * Không tự gọi lại khi lỗi: màn có nút Thử lại (mục 7.0), và gọi lại mãi khi mất mạng chỉ làm chậm máy.
 * `networkMode: 'always'`: mặc định 'online' tạm dừng lệnh khi máy báo mất mạng, màn treo ở "đang tải" và lệnh ghi
 * tự gửi khi có mạng lại mà người dùng không biết. Gửi luôn để lỗi mạng hiện ngay thành trạng thái Mất mạng (mục 7.0).
 */
export function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: { retry: false, refetchOnWindowFocus: false, networkMode: 'always' },
      mutations: { retry: false, networkMode: 'always' },
    },
  })
}
