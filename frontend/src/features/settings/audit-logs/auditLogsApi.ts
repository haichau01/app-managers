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
  /** Nơi xảy ra, khi danh sách gồm nhiều nơi: tên khu trọ (PM14). */
  readonly place?: string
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

export const auditLogsQueryKey = ['audit-logs'] as const

/** Đường dẫn xem nhật ký kèm bộ lọc; ô để trống thì không gửi. */
export function auditLogPath(
  path: string,
  filter: AuditLogFilter,
  before: number | null,
  extraParameters: Readonly<Record<string, string>> = {},
): string {
  const parameters = {
    ...extraParameters,
    ...filter,
    before: before === null ? '' : String(before),
  }
  const query = new URLSearchParams(Object.entries(parameters).filter(([, value]) => value !== ''))
  return query.size === 0 ? path : `${path}?${query.toString()}`
}

/** API xem nhật ký (F36, M20). Chỉ chủ tiệm, chỉ đọc. */
export const auditLogsApi = {
  list(filter: AuditLogFilter, before: number | null, signal?: AbortSignal): Promise<AuditLogPage> {
    return httpClient.get<AuditLogPage>(auditLogPath('/api/audit-logs', filter, before), signal)
  },
}
