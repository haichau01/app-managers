import { useState, type ReactNode } from 'react'
import { vietnamDateOf } from '../../shared/format/dateTime'
import { presetPeriod, type Period } from '../../shared/period/period'
import { PeriodPicker } from '../../shared/period/PeriodPicker'
import type { AuditLogFilter, AuditLogPage } from '../settings/audit-logs/auditLogsApi'
import {
  AuditLogResults,
  auditLogSearchLabel,
  type LogPerson,
} from '../settings/audit-logs/AuditLogView'
import { RentalSearch } from './RentalSearch'

interface RentalLogsProps {
  /** Bỏ trống thì không có ô lọc theo người. */
  people?: readonly LogPerson[]
  /** Ô lọc riêng của trang, đứng trước ô thời gian. */
  filters?: ReactNode
  queryKey: readonly unknown[]
  loadPage: (
    filter: AuditLogFilter,
    before: number | null,
    signal: AbortSignal,
  ) => Promise<AuditLogPage>
}

/** Nhật ký phòng trọ (PF14, PM14, PM16): mở ra là 7 ngày qua; máy tính xếp thành cột. */
export function RentalLogs({ people, filters, queryKey, loadPage }: RentalLogsProps) {
  const today = vietnamDateOf(new Date())
  const [period, setPeriod] = useState<Period>(() => presetPeriod('LAST_7_DAYS', today))
  const [userId, setUserId] = useState('')
  const [search, setSearch] = useState('')
  const isAllTime = period.preset === 'ALL_TIME'
  const filter: AuditLogFilter = {
    from: isAllTime ? '' : period.from,
    to: isAllTime ? '' : period.to,
    userId,
    search,
  }

  return (
    <div className="rental-logs">
      <RentalSearch
        className="list-search"
        label={auditLogSearchLabel}
        value={search}
        onChange={setSearch}
      />
      <div className="rental-filters rental-chips">
        {filters}
        <PeriodPicker period={period} today={today} onChange={setPeriod} />
        {people && (
          <div className="field">
            <label className="visually-hidden" htmlFor="rental-log-person">
              Người
            </label>
            <select
              id="rental-log-person"
              className="text-input"
              value={userId}
              onChange={(event) => {
                setUserId(event.target.value)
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
      </div>
      <div className="list-columns-header" aria-hidden="true">
        <span>Lúc</span>
        <span>Nhà trọ</span>
        <span>Người</span>
        <span>Việc</span>
      </div>
      <AuditLogResults filter={filter} people={people} queryKey={queryKey} loadPage={loadPage} />
    </div>
  )
}
