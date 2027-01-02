import { httpClient } from '../../../shared/api/httpClient'
import type { UserRole } from '../../auth/userRole'

export type UserStatus = 'ACTIVE' | 'LOCKED'

/** Một người dùng ở M20, đúng `UserSummary` của `/api/users` (không có mật khẩu). */
export interface UserSummary {
  readonly id: number
  readonly username: string
  readonly lastName: string | null
  readonly firstName: string
  /** Họ tên đầy đủ do máy chủ ghép (mục 3.2). */
  readonly fullName: string
  readonly role: UserRole
  readonly status: UserStatus
}

export interface NewUser {
  readonly username: string
  readonly lastName: string | null
  readonly firstName: string
  readonly password: string
  readonly role: UserRole
}

/** T28: chỉ họ tên và vai trò. */
export interface UserChanges {
  readonly lastName: string | null
  readonly firstName: string
  readonly role: UserRole
}

/** Tài khoản đã xoá, còn khôi phục được (F54, PF26). */
export interface DeletedUser {
  readonly id: number
  readonly username: string
  readonly fullName: string
  readonly role: UserRole
  readonly deletedAt: string
  readonly deletedByName: string
  readonly restorableUntil: string
}

export const usersQueryKey = ['users'] as const
export const usersTrashQueryKey = [...usersQueryKey, 'trash'] as const

/** API quản lý người dùng (F37, M20). Chỉ chủ tiệm. */
export const usersApi = {
  list(signal?: AbortSignal): Promise<readonly UserSummary[]> {
    return httpClient.get<readonly UserSummary[]>('/api/users', signal)
  },

  async create(user: NewUser): Promise<number> {
    const created = await httpClient.post<{ id: number }>('/api/users', user)
    return created.id
  },

  async update(userId: number, changes: UserChanges): Promise<void> {
    await httpClient.put<undefined>(`/api/users/${String(userId)}`, changes)
  },

  async lock(userId: number): Promise<void> {
    await httpClient.post<undefined>(`/api/users/${String(userId)}/lock`, {})
  },

  async unlock(userId: number): Promise<void> {
    await httpClient.post<undefined>(`/api/users/${String(userId)}/unlock`, {})
  },

  async remove(userId: number, confirmedName: string): Promise<void> {
    await httpClient.delete<undefined>(
      `/api/users/${String(userId)}?confirmedName=${encodeURIComponent(confirmedName)}`,
    )
  },

  listTrash(signal?: AbortSignal): Promise<readonly DeletedUser[]> {
    return httpClient.get<readonly DeletedUser[]>('/api/users/trash', signal)
  },

  async restore(userId: number): Promise<void> {
    await httpClient.post<undefined>(`/api/users/${String(userId)}/restore`, {})
  },

  async resetPassword(userId: number, newPassword: string): Promise<void> {
    await httpClient.post<undefined>(`/api/users/${String(userId)}/reset-password`, { newPassword })
  },
}
