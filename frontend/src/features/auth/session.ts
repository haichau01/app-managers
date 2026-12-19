import { createContext, useContext } from 'react'
import type { CurrentUser } from './authApi'

/** Phiên đăng nhập đang dùng: người đăng nhập và việc kết thúc phiên mà app phải lo. */
export interface Session {
  readonly user: CurrentUser
  /** Máy chủ đã kết thúc phiên (đổi mật khẩu, mục 11.3; nạp bản sao lưu, mục 4.11): về màn đăng nhập kèm câu báo. */
  readonly endSession: (notice: string) => void
  /** Đọc lại người đăng nhập từ máy chủ, ví dụ sau khi chủ tiệm sửa họ tên của chính mình ở M20. */
  readonly refreshUser: () => Promise<void>
}

export const SessionContext = createContext<Session | null>(null)

/** Chỉ dùng trong phần app sau khi đăng nhập. */
export function useSession(): Session {
  const session = useContext(SessionContext)
  if (session === null) {
    throw new Error('useSession chỉ dùng được sau khi đăng nhập')
  }
  return session
}
