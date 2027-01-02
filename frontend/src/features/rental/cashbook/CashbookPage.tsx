import { Link, useSearchParams } from 'react-router'
import { formatDateTime, formatShortDateTime, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { PagedListFooter } from '../../../shared/PagedListFooter'
import { PeriodPicker } from '../../../shared/period/PeriodPicker'
import { periodFromParams, writePeriodParams } from '../../../shared/period/period'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { usePagedList } from '../../../shared/usePagedList'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type Fund, type FundEntryFilter, type FundEntryListItem } from '../rentalApi'
import { bankAccountNote, choicesOf, fundEntryKindLabels, signedAmount } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useFunds } from '../useRental'
import './cashbook.css'

const fundParam = 'fund'
const kindParam = 'kind'

/** PM12: số dư từng quỹ của khu và giao dịch theo kỳ (PF22). */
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

  const transferPath = `${rentalPaths.newFundEntry(property.id)}?kind=FUND_TRANSFER`

  function changeParams(change: (params: URLSearchParams) => void) {
    const next = new URLSearchParams(searchParams)
    change(next)
    setSearchParams(next, { replace: true })
  }

  return (
    <div className="rental-page rental-cashbook">
      <PropertyPageHeader
        title="Sổ quỹ"
        actions={
          canWrite && (
            <>
              <Link className="button button-plain wide-only" to={transferPath}>
                Chuyển quỹ
              </Link>
              <Link
                className="button-primary"
                to={rentalPaths.newFundEntry(property.id)}
                aria-label="Thêm phiếu thu, chi"
              >
                <span>
                  + Phiếu<span className="wide-only"> thu, chi</span>
                </span>
              </Link>
            </>
          )
        }
      />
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
        {(funds) => <FundBalances funds={funds} />}
      </ScreenStateView>
      <div className="rental-panel fund-entries">
        <div className="rental-filters rental-chips">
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
            choices={(fundsQuery.data ?? []).map((fund) => ({
              value: String(fund.id),
              label: fund.name,
            }))}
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
          {canWrite && (
            <Link className="button button-plain narrow-only" to={transferPath}>
              Chuyển quỹ
            </Link>
          )}
        </div>
        <FundEntryList propertyId={property.id} filter={filter} />
      </div>
    </div>
  )
}

/** Tài khoản đã ngừng dùng mà hết tiền thì không hiện, cho gọn. */
function FundBalances({ funds }: { funds: readonly Fund[] }) {
  const shownFunds = funds.filter((fund) => fund.isActive || fund.balance !== 0)
  return (
    <ul className="fund-balances" aria-label="Số dư từng quỹ">
      {shownFunds.map((fund) => (
        <li key={fund.id}>
          <span className="fund-balance-name">{fund.name}</span>
          <strong className={`fund-balance ${fund.balance < 0 ? 'negative-amount' : ''}`}>
            {formatMoney(fund.balance)}
          </strong>
          <span className="note">
            {bankAccountNote(fund)}
            {!fund.isActive && (fund.isDeleted ? ' (đã xoá)' : ' (ngừng dùng)')}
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
          <>
            <div className="list-columns-header fund-entry-columns" aria-hidden="true">
              <span>Thời gian</span>
              <span>Mã phiếu</span>
              <span>Nội dung</span>
              <span>Quỹ</span>
              <span>Số tiền</span>
            </div>
            <ul ref={list.listRef} className="fund-entry-rows" aria-label="Giao dịch">
              {entries.map((entry) => (
                <li key={entry.id}>
                  <FundEntryRow propertyId={propertyId} entry={entry} isDesktop={list.isDesktop} />
                </li>
              ))}
            </ul>
          </>
        )}
      </ScreenStateView>
      <PagedListFooter list={list} itemName="giao dịch" />
    </>
  )
}

/** Phiếu đã huỷ gạch ngang và có chữ "Đã huỷ", không chỉ dựa vào màu (8.1). */
function FundEntryRow({
  propertyId,
  entry,
  isDesktop,
}: {
  propertyId: number
  entry: FundEntryListItem
  isDesktop: boolean
}) {
  const isCancelled = entry.status === 'CANCELLED'
  const amountClass = entry.direction === 'IN' ? 'positive-amount' : 'negative-amount'
  return (
    <Link
      className={`fund-entry-row fund-entry-columns ${isCancelled ? 'fund-entry-cancelled' : ''}`}
      to={rentalPaths.fundEntry(propertyId, entry.id)}
    >
      <span className="fund-entry-text">
        {isCancelled && <strong className="fund-entry-state">Đã huỷ</strong>}{' '}
        <span>{entry.description}</span>
      </span>
      <span className={`fund-entry-amount ${amountClass}`}>
        {signedAmount(entry.direction, entry.amount)}
      </span>
      <span className="note fund-entry-note">
        <span className="fund-entry-code">{entry.code}</span>
        <span className="list-separator"> · </span>
        <span className="fund-entry-time">
          {isDesktop ? formatDateTime(entry.occurredAt) : formatShortDateTime(entry.occurredAt)}
        </span>
        <span className="list-separator"> · </span>
        <span className="fund-entry-fund">{entry.fundName}</span>
      </span>
    </Link>
  )
}
