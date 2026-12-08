import { useInfiniteQuery, type InfiniteData } from '@tanstack/react-query'
import { useState } from 'react'
import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { errorMessageForCode, errorMessageOf } from '../../../shared/api/errorMessages'
import { formatDateTime } from '../../../shared/format/dateTime'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { UserSummary } from '../users/usersApi'
import { useUsers } from '../users/useUsers'
import { actionLabel, actorLabel, fieldLabel, isShownField, valueLabel } from './auditLogLabels'
import {
  auditLogsApi,
  auditLogsQueryKey,
  usersEntityType,
  type AuditLogEntry,
  type AuditLogFilter,
  type AuditLogPage,
} from './auditLogsApi'
import './auditLogs.css'

const noFilter: AuditLogFilter = { from: '', to: '', userId: '' }

/** M20, mục Nhật ký (F36): chỉ xem; mới nhất trước, lọc theo khoảng ngày và người (T31). */
export function AuditLogsPage() {
  const [filter, setFilter] = useState<AuditLogFilter>(noFilter)
  const users = useUsers()
  // Ngày dạng 2026-12-05 so được như chuỗi
  const isRangeValid = filter.from === '' || filter.to === '' || filter.from <= filter.to

  return (
    <>
      <BreadcrumbHeading to=".." parentLabel="Cài đặt" title="Nhật ký" />
      <AuditLogFilters
        filter={filter}
        users={users.data ?? []}
        rangeError={isRangeValid ? undefined : errorMessageForCode('INVALID_DATE_RANGE')}
        onChange={setFilter}
      />
      {users.isError && (
        <UsersLoadError
          onRetry={() => {
            void users.refetch()
          }}
        />
      )}
      {isRangeValid && <AuditLogResults filter={filter} users={users.data ?? []} />}
    </>
  )
}

/** Nhật ký vẫn xem được khi không tải được danh sách người dùng; chỉ thiếu lọc theo người và tên người bị tác động. */
function UsersLoadError({ onRetry }: { onRetry: () => void }) {
  return (
    <div className="audit-users-error">
      <p className="form-error" role="alert">
        Không tải được danh sách người dùng: chưa lọc theo người được.
      </p>
      <button type="button" className="button" onClick={onRetry}>
        Thử lại
      </button>
    </div>
  )
}

interface AuditLogFiltersProps {
  filter: AuditLogFilter
  users: readonly UserSummary[]
  rangeError?: string
  onChange: (filter: AuditLogFilter) => void
}

function AuditLogFilters({ filter, users, rangeError, onChange }: AuditLogFiltersProps) {
  return (
    <div className="audit-filters">
      <div className="field">
        <label className="field-label" htmlFor="audit-from">
          Từ ngày
        </label>
        <input
          id="audit-from"
          className="text-input"
          type="date"
          value={filter.from}
          aria-describedby={rangeError ? 'audit-range-error' : undefined}
          aria-invalid={rangeError !== undefined}
          onChange={(event) => {
            onChange({ ...filter, from: event.target.value })
          }}
        />
      </div>
      <div className="field">
        <label className="field-label" htmlFor="audit-to">
          Đến ngày
        </label>
        <input
          id="audit-to"
          className="text-input"
          type="date"
          value={filter.to}
          aria-describedby={rangeError ? 'audit-range-error' : undefined}
          aria-invalid={rangeError !== undefined}
          onChange={(event) => {
            onChange({ ...filter, to: event.target.value })
          }}
        />
      </div>
      <div className="field">
        <label className="field-label" htmlFor="audit-user">
          Người
        </label>
        <select
          id="audit-user"
          className="text-input"
          value={filter.userId}
          onChange={(event) => {
            onChange({ ...filter, userId: event.target.value })
          }}
        >
          <option value="">Mọi người</option>
          {users.map((user) => (
            <option key={user.id} value={String(user.id)}>
              {user.fullName}
            </option>
          ))}
        </select>
      </div>
      {rangeError && (
        <p id="audit-range-error" className="field-error audit-range-error" role="alert">
          {rangeError}
        </p>
      )}
    </div>
  )
}

function AuditLogResults({
  filter,
  users,
}: {
  filter: AuditLogFilter
  users: readonly UserSummary[]
}) {
  const query = useInfiniteQuery({
    queryKey: auditLogsQueryKey(filter),
    queryFn: ({ pageParam, signal }) => auditLogsApi.list(filter, pageParam, signal),
    initialPageParam: null as number | null,
    getNextPageParam: (lastPage) => lastPage.nextBefore,
  })

  return (
    <ScreenStateView
      state={queryScreenState(query, (data) => entriesOf(data).length === 0)}
      emptyMessage="Không có dòng nhật ký nào trong khoảng này."
      onRetry={() => {
        void query.refetch()
      }}
    >
      {(data) => (
        <>
          <ol className="audit-list">
            {entriesOf(data).map((entry) => (
              <li key={entry.id}>
                <AuditLogCard entry={entry} users={users} />
              </li>
            ))}
          </ol>
          {query.isFetchNextPageError && (
            <p className="form-error" role="alert">
              {errorMessageOf(query.error)}
            </p>
          )}
          {query.hasNextPage && (
            <button
              type="button"
              className="button full-width"
              disabled={query.isFetchingNextPage}
              onClick={() => {
                void query.fetchNextPage()
              }}
            >
              {query.isFetchingNextPage ? 'Đang tải…' : 'Xem thêm'}
            </button>
          )}
        </>
      )}
    </ScreenStateView>
  )
}

function entriesOf(data: InfiniteData<AuditLogPage>): readonly AuditLogEntry[] {
  return data.pages.flatMap((page) => page.items)
}

function AuditLogCard({ entry, users }: { entry: AuditLogEntry; users: readonly UserSummary[] }) {
  const changedFields = Object.keys({ ...entry.oldValues, ...entry.newValues }).filter((field) =>
    isShownField(entry.entityType, field),
  )
  const affectedUser =
    entry.entityType === usersEntityType
      ? users.find((user) => user.id === entry.entityId)
      : undefined

  return (
    <article className="audit-card">
      <p className="note audit-time">{formatDateTime(entry.createdAt)}</p>
      <p className="audit-summary">
        <strong>{actionLabel(entry.action)}</strong>
        {' · '}
        {actorLabel(entry.actorType, entry.userFullName)}
      </p>
      {affectedUser && <p className="note">Người dùng: {affectedUser.fullName}</p>}
      {changedFields.length > 0 && (
        <ul className="audit-changes">
          {changedFields.map((field) => (
            <li key={field}>
              {fieldLabel(entry.entityType, field)}: <ChangedValue entry={entry} field={field} />
            </li>
          ))}
        </ul>
      )}
    </article>
  )
}

/** "cũ → mới"; tạo mới chỉ có giá trị sau. */
function ChangedValue({ entry, field }: { entry: AuditLogEntry; field: string }) {
  const newValue = valueLabel(entry.entityType, field, entry.newValues?.[field])
  if (entry.oldValues === null) {
    return <>{newValue}</>
  }
  const oldValue = valueLabel(entry.entityType, field, entry.oldValues[field])
  return (
    <>
      {oldValue} → {newValue}
    </>
  )
}
