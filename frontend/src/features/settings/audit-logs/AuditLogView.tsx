import { useInfiniteQuery, type InfiniteData } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageForCode, errorMessageOf } from '../../../shared/api/errorMessages'
import { formatDateTime } from '../../../shared/format/dateTime'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { SearchIcon } from '../../../shared/SearchIcon'
import { useDebouncedValue } from '../../../shared/useDebouncedValue'
import {
  actionLabel,
  actorLabel,
  fieldLabel,
  isShownField,
  usersEntityType,
  valueLabel,
} from './auditLogLabels'
import type { AuditLogEntry, AuditLogFilter, AuditLogPage } from './auditLogsApi'
import './auditLogs.css'

const noFilter: AuditLogFilter = { from: '', to: '', userId: '', search: '' }
const searchDelayMs = 400

export const auditLogSearchLabel = 'Tìm việc, tên, mã phiếu, số tiền'

/** Người chọn được ở ô lọc, cũng để hiện tên người bị tác động. */
export interface LogPerson {
  readonly id: number
  readonly fullName: string
}

interface AuditLogSource {
  /** Bỏ trống thì không có ô lọc theo người. */
  people?: readonly LogPerson[]
  /** Khoá dữ liệu của nơi ghi nhật ký; bộ lọc được nối thêm vào. */
  queryKey: readonly unknown[]
  loadPage: (
    filter: AuditLogFilter,
    before: number | null,
    signal: AbortSignal,
  ) => Promise<AuditLogPage>
}

/** Xem nhật ký: tìm theo chữ, lọc theo khoảng ngày và người (T31), mới nhất trước. Dùng cho M20 và nhật ký phòng trọ (PM14, PM15). */
export function AuditLogView(source: AuditLogSource) {
  const [filter, setFilter] = useState<AuditLogFilter>(noFilter)
  // Ngày dạng 2026-12-05 so được như chuỗi
  const isRangeValid = filter.from === '' || filter.to === '' || filter.from <= filter.to

  return (
    <>
      <AuditLogFilters
        filter={filter}
        people={source.people}
        rangeError={isRangeValid ? undefined : errorMessageForCode('INVALID_DATE_RANGE')}
        onChange={setFilter}
      />
      {isRangeValid && <AuditLogResults filter={filter} {...source} />}
    </>
  )
}

interface AuditLogFiltersProps {
  filter: AuditLogFilter
  people?: readonly LogPerson[]
  rangeError?: string
  onChange: (filter: AuditLogFilter) => void
}

function AuditLogFilters({ filter, people, rangeError, onChange }: AuditLogFiltersProps) {
  return (
    <div className="audit-filters">
      <div className="search-field audit-search">
        <SearchIcon />
        <input
          className="text-input"
          type="search"
          placeholder={auditLogSearchLabel}
          aria-label={auditLogSearchLabel}
          autoComplete="off"
          value={filter.search}
          onChange={(event) => {
            onChange({ ...filter, search: event.target.value })
          }}
        />
      </div>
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
      {people && (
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
            {people.map((person) => (
              <option key={person.id} value={String(person.id)}>
                {person.fullName}
              </option>
            ))}
          </select>
        </div>
      )}
      {rangeError && (
        <p id="audit-range-error" className="field-error audit-range-error" role="alert">
          {rangeError}
        </p>
      )}
    </div>
  )
}

interface AuditLogResultsProps extends AuditLogSource {
  filter: AuditLogFilter
}

/** Danh sách dòng nhật ký theo bộ lọc có sẵn, cho trang có ô lọc riêng. */
export function AuditLogResults({
  filter: currentFilter,
  people = [],
  queryKey,
  loadPage,
}: AuditLogResultsProps) {
  const search = useDebouncedValue(currentFilter.search.trim(), searchDelayMs)
  const filter = { ...currentFilter, search }
  const query = useInfiniteQuery({
    queryKey: [...queryKey, filter],
    queryFn: ({ pageParam, signal }) => loadPage(filter, pageParam, signal),
    initialPageParam: null as number | null,
    getNextPageParam: (lastPage) => lastPage.nextBefore,
  })

  return (
    <ScreenStateView
      state={queryScreenState(query, (data) => entriesOf(data).length === 0)}
      emptyMessage={
        search === ''
          ? 'Không có dòng nhật ký nào trong khoảng này.'
          : `Không tìm thấy "${search}" trong khoảng này.`
      }
      onRetry={() => {
        void query.refetch()
      }}
    >
      {(data) => (
        <>
          <ol className="audit-list card-rows">
            {entriesOf(data).map((entry) => (
              <li key={entry.id}>
                <AuditLogCard entry={entry} people={people} />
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

function AuditLogCard({ entry, people }: { entry: AuditLogEntry; people: readonly LogPerson[] }) {
  const changedFields = Object.keys({ ...entry.oldValues, ...entry.newValues }).filter((field) =>
    isShownField(entry.entityType, field),
  )
  const affectedUser =
    entry.entityType === usersEntityType
      ? people.find((person) => person.id === entry.entityId)
      : undefined

  return (
    <article className="audit-card">
      <p className="note audit-time">
        <span>{formatDateTime(entry.createdAt)}</span>
        {entry.place !== undefined && (
          <>
            <span className="audit-separator"> · </span>
            <span className="audit-place">{entry.place}</span>
          </>
        )}
      </p>
      <p className="audit-summary">
        <strong className="audit-action">{actionLabel(entry.action)}</strong>
        <span className="audit-separator"> · </span>
        <span className="audit-actor">{actorLabel(entry.actorType, entry.userFullName)}</span>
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
  // Nhật ký phòng trọ ghi cả dòng để biết là phòng nào; trường không đổi thì chỉ hiện một giá trị
  if (oldValue === newValue) {
    return <>{newValue}</>
  }
  return (
    <>
      {oldValue} → {newValue}
    </>
  )
}
