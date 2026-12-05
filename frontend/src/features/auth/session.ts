import { createContext, useContext } from 'react'
import type { CurrentUser } from './authApi'

/** Phiên đăng nhập đang dùng: người đăng nhập và việc kết thúc phiên mà app phải lo. */
export interface Session {
  readonly user: CurrentUser
  /** Đổi mật khẩu xong thì máy chủ đã kết thúc mọi phiên (mục 11.3): về màn đăng nhập. */
  readonly endAfterPasswordChange: () => void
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
