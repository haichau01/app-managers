import { httpClient } from '../../shared/api/httpClient'
import { getInstallationId } from './installationId'
import type { UserRole } from './userRole'

/** Người đang đăng nhập, đúng `CurrentUserResponse` của `/api/auth` (không có mật khẩu hay mã phiên). */
export interface CurrentUser {
  readonly userId: number
  readonly displayName: string
  readonly role: UserRole
}

/** API đăng nhập (F01). Máy chủ giữ phiên bằng cookie HttpOnly nên React không cầm mã phiên. */
export const authApi = {
  getCurrentUser(signal?: AbortSignal): Promise<CurrentUser> {
    return httpClient.get<CurrentUser>('/api/auth/me', signal)
  },

  logIn(username: string, password: string): Promise<CurrentUser> {
    return httpClient.post<CurrentUser>('/api/auth/login', {
      username,
      password,
      installationId: getInstallationId(),
    })
  },

  async logOut(): Promise<void> {
    await httpClient.post<undefined>('/api/auth/logout', {})
  },

  async changePassword(currentPassword: string, newPassword: string): Promise<void> {
    await httpClient.post<undefined>('/api/auth/change-password', { currentPassword, newPassword })
  },
}
