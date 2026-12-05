import { httpClient } from '../../../shared/api/httpClient'

export type ActorType = 'USER' | 'ADMIN' | 'SYSTEM'

/** Giá trị trước, sau của một dòng nhật ký: tên trường JSON → giá trị (mục 9.3, không có mật khẩu). */
export type AuditValues = Readonly<Record<string, unknown>>

/** Bảng người dùng trong nhật ký (mục 9.3): dòng về người dùng thì hiện thêm người bị tác động. */
export const usersEntityType = 'users'

/** Một dòng nhật ký, đúng `AuditLogEntryResponse` của `/api/audit-logs`. */
export interface AuditLogEntry {
  readonly id: number
  readonly createdAt: string
  readonly actorType: ActorType
  readonly userFullName: string | null
  readonly action: string
  readonly entityType: string
  readonly entityId: number
  readonly oldValues: AuditValues | null
  readonly newValues: AuditValues | null
}

export interface AuditLogPage {
  readonly items: readonly AuditLogEntry[]
  /** Đưa vào `before` để lấy trang sau; null khi hết. */
  readonly nextBefore: number | null
}

/** Lọc theo khoảng ngày giờ Việt Nam và người (T31). Ngày dạng 2026-12-05; trống là không lọc. */
export interface AuditLogFilter {
  readonly from: string
  readonly to: string
  readonly userId: string
}

export const auditLogsQueryKey = (filter: AuditLogFilter) => ['audit-logs', filter] as const

/** API xem nhật ký (F36, M20). Chỉ chủ tiệm, chỉ đọc. */
export const auditLogsApi = {
  list(filter: AuditLogFilter, before: number | null, signal?: AbortSignal): Promise<AuditLogPage> {
    const query = new URLSearchParams()
    if (filter.from !== '') {
      query.set('from', filter.from)
    }
    if (filter.to !== '') {
      query.set('to', filter.to)
    }
    if (filter.userId !== '') {
      query.set('userId', filter.userId)
    }
    if (before !== null) {
      query.set('before', String(before))
    }
    const queryString = query.toString()
    return httpClient.get<AuditLogPage>(
      queryString === '' ? '/api/audit-logs' : `/api/audit-logs?${queryString}`,
      signal,
    )
  },
}
