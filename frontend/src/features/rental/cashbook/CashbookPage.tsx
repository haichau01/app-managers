import { Link, useSearchParams } from 'react-router'
import { formatDateTime, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { PagedListFooter } from '../../../shared/PagedListFooter'
import { PageHeading } from '../../../shared/PageHeading'
import { PeriodPicker } from '../../../shared/period/PeriodPicker'
import { periodFromParams, writePeriodParams } from '../../../shared/period/period'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { usePagedList } from '../../../shared/usePagedList'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type Fund, type FundEntryFilter, type FundEntryListItem } from '../rentalApi'
import { bankAccountNote, choicesOf, fundEntryKindLabels, signedAmount } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useFunds } from '../useRental'
import './cashbook.css'

const fundParam = 'fund'
const kindParam = 'kind'

/** PM12: số dư từng quỹ của khu và giao dịch theo kỳ (PF22). Nhận cọc, trả cọc sẽ có ở đây khi làm xong hợp đồng. */
export function CashbookPage() {
  const { property, canWrite } = usePropertyScope()
  const [searchParams, setSearchParams] = useSearchParams()
  const [notice] = useNoticeFromPreviousPage()
  const fundsQuery = useFunds(property.id)
  const today = vietnamDateOf(new Date())
  const period = periodFromParams(searchParams, today, 'THIS_MONTH')
  const filter: FundEntryFilter = {
    from: period.from,
    to: period.to,
    fundId: searchParams.get(fundParam) ?? '',
    kind: searchParams.get(kindParam) ?? '',
  }

  function changeParams(change: (params: URLSearchParams) => void) {
    const next = new URLSearchParams(searchParams)
    change(next)
    setSearchParams(next, { replace: true })
  }

  return (
    <div className="rental-page rental-cashbook">
      <PageHeading title="Sổ quỹ" />
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(fundsQuery)}
        emptyMessage=""
        onRetry={() => {
          void fundsQuery.refetch()
        }}
      >
        {(funds) => (
          <>
            <FundBalances funds={funds} />
            <div className="fund-entry-filters">
              <PeriodPicker
                period={period}
                today={today}
                onChange={(next) => {
                  changeParams((params) => {
                    writePeriodParams(params, next)
                  })
                }}
              />
              <FilterSelect
                id="fund-filter"
                label="Lọc theo quỹ"
                allLabel="Mọi quỹ"
                choices={funds.map((fund) => ({ value: String(fund.id), label: fund.name }))}
                value={filter.fundId}
                onChange={(value) => {
                  changeParams((params) => {
                    params.set(fundParam, value)
                  })
                }}
              />
              <FilterSelect
                id="kind-filter"
                label="Lọc theo loại phiếu"
                allLabel="Mọi loại phiếu"
                choices={choicesOf(fundEntryKindLabels)}
                value={filter.kind}
                onChange={(value) => {
                  changeParams((params) => {
                    params.set(kindParam, value)
                  })
                }}
              />
            </div>
          </>
        )}
      </ScreenStateView>
      <FundEntryList propertyId={property.id} filter={filter} />
      {canWrite && (
        <Link
          className="button-primary full-width sticky-action"
          to={rentalPaths.newFundEntry(property.id)}
        >
          Tạo phiếu
        </Link>
      )}
    </div>
  )
}

/** Tài khoản đã ngừng dùng mà hết tiền thì không hiện, cho gọn. */
function FundBalances({ funds }: { funds: readonly Fund[] }) {
  const shownFunds = funds.filter((fund) => fund.isActive || fund.balance !== 0)
  return (
    <ul className="rental-cards fund-balances" aria-label="Số dư từng quỹ">
      {shownFunds.map((fund) => (
        <li key={fund.id} className="rental-card">
          <span className="rental-card-title">{fund.name}</span>
          <strong className={`fund-balance ${fund.balance < 0 ? 'negative-amount' : ''}`}>
            {formatMoney(fund.balance)}
          </strong>
          <span className="note">
            {bankAccountNote(fund)}
            {!fund.isActive && ' (ngừng dùng)'}
          </span>
        </li>
      ))}
    </ul>
  )
}

interface FilterSelectProps {
  id: string
  label: string
  allLabel: string
  choices: readonly { readonly value: string; readonly label: string }[]
  value: string
  onChange: (value: string) => void
}

function FilterSelect({ id, label, allLabel, choices, value, onChange }: FilterSelectProps) {
  return (
    <div className="field">
      <label className="visually-hidden" htmlFor={id}>
        {label}
      </label>
      <select
        id={id}
        className="text-input"
        value={value}
        onChange={(event) => {
          onChange(event.target.value)
        }}
      >
        <option value="">{allLabel}</option>
        {choices.map((choice) => (
          <option key={choice.value} value={choice.value}>
            {choice.label}
          </option>
        ))}
      </select>
    </div>
  )
}

function FundEntryList({ propertyId, filter }: { propertyId: number; filter: FundEntryFilter }) {
  const list = usePagedList({
    queryKey: [...rentalQueryKeys.fundEntries(propertyId), filter],
    fetchPage: (page, signal) => rentalApi.listFundEntries(propertyId, filter, page, signal),
    totalCountOf: (page) => page.totalCount,
  })

  return (
    <>
      <ScreenStateView
        state={list.state}
        emptyMessage="Không có phiếu nào trong thời gian này"
        onRetry={list.retry}
      >
        {(entries) => (
          <ul ref={list.listRef} className="fund-entry-rows" aria-label="Giao dịch">
            {entries.map((entry) => (
              <li key={entry.id}>
                <FundEntryRow propertyId={propertyId} entry={entry} />
              </li>
            ))}
          </ul>
        )}
      </ScreenStateView>
      <PagedListFooter list={list} itemName="giao dịch" />
    </>
  )
}

/** Phiếu đã huỷ gạch ngang và có chữ "Đã huỷ", không chỉ dựa vào màu (8.1). */
function FundEntryRow({ propertyId, entry }: { propertyId: number; entry: FundEntryListItem }) {
  const isCancelled = entry.status === 'CANCELLED'
  const amountClass = entry.direction === 'IN' ? 'positive-amount' : 'negative-amount'
  return (
    <Link
      className={`rental-card fund-entry-row ${isCancelled ? 'fund-entry-cancelled' : ''}`}
      to={rentalPaths.fundEntry(propertyId, entry.id)}
    >
      <span className="rental-card-title fund-entry-text">{entry.description}</span>
      <span className={`fund-entry-amount ${amountClass}`}>
        {signedAmount(entry.direction, entry.amount)}
      </span>
      <span className="note fund-entry-note">
        {isCancelled && <strong>Đã huỷ · </strong>}
        {entry.code} · {formatDateTime(entry.occurredAt)} · {entry.fundName}
      </span>
    </Link>
  )
}
