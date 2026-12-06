import { Link, useSearchParams } from 'react-router'
import { formatTime, vietnamDateOf } from '../../../shared/format/dateTime'
import { PageHeading } from '../../../shared/PageHeading'
import { PeriodPicker } from '../../../shared/period/PeriodPicker'
import {
  periodFromParams,
  dayHeading,
  periodSearch,
  writePeriodParams,
  type Period,
} from '../../../shared/period/period'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { orderDetailPath } from '../sales/salesPaths'
import type {
  BalanceSummary,
  CashbookBalances,
  FundEntryKind,
  FundEntryListFilter,
  FundEntryListItem,
  FundScope,
  FundSummary,
} from './cashbookApi'
import { fundEntryKindLabel, fundEntryKinds, signedAmount } from './cashbookLabels'
import {
  cashbookParams,
  fundBalancesPath,
  fundEntryDetailPath,
  newFundEntryPath,
} from './cashbookPaths'
import { BalanceView } from './BalanceView'
import { useBalances, useFundEntryList } from './useCashbook'
import './cashbook.css'

const scopes: readonly { scope: FundScope; label: string }[] = [
  { scope: 'CASH', label: 'Tiền mặt' },
  { scope: 'BANK_ACCOUNTS', label: 'Ngân hàng' },
  { scope: 'TOTAL', label: 'Tổng quỹ' },
]

/**
 * M12: tiền vào, ra và còn lại theo kỳ (F25), chỉ chủ tiệm. Bốn số tổng lấy từ số dư, nên lọc loại hay quỹ chỉ đổi
 * danh sách giao dịch. Xuất file làm ở giai đoạn 4 (T41).
 */
export function CashbookPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [notice] = useNoticeFromPreviousPage()
  const today = vietnamDateOf(new Date())
  const period = periodFromParams(searchParams, today)
  const scope =
    scopes.find((candidate) => candidate.scope === searchParams.get(cashbookParams.scope))?.scope ??
    'CASH'
  const balancesQuery = useBalances(period.from, period.to)
  const filter: FundEntryListFilter = {
    scope,
    from: period.from,
    to: period.to,
    fundId: idParam(searchParams.get(cashbookParams.fundId)),
    kind: fundEntryKinds.find((kind) => kind === searchParams.get(cashbookParams.kind)) ?? null,
  }

  function changeParams(change: (params: URLSearchParams) => void) {
    setSearchParams(
      (current) => {
        const next = new URLSearchParams(current)
        change(next)
        return next
      },
      { replace: true },
    )
  }

  return (
    <div className="cashbook-page list-page">
      {/* Máy tính: menu trên đã tô đậm trang đang mở, bỏ chữ tiêu đề cho gọn */}
      <PageHeading title="Sổ quỹ" className="visually-hidden-on-desktop" />
      <p className="form-success" role="status">
        {notice}
      </p>
      <PeriodPicker
        period={period}
        today={today}
        onChange={(next: Period) => {
          changeParams((params) => {
            writePeriodParams(params, next)
          })
        }}
      />
      <div className="filter-buttons" role="group" aria-label="Quỹ">
        {scopes.map((candidate) => (
          <button
            key={candidate.scope}
            type="button"
            className="filter-button"
            aria-pressed={candidate.scope === scope}
            onClick={() => {
              changeParams((params) => {
                params.set(cashbookParams.scope, candidate.scope)
                // Quỹ đang lọc có thể không thuộc tab mới
                params.delete(cashbookParams.fundId)
              })
            }}
          >
            {candidate.label}
          </button>
        ))}
      </div>
      <ScreenStateView
        state={queryScreenState(balancesQuery)}
        emptyMessage=""
        onRetry={() => {
          void balancesQuery.refetch()
        }}
      >
        {(balances) => (
          <>
            <BalanceView balance={balanceOf(balances, scope)} />
            <Link className="button full-width" to={`${fundBalancesPath}?${periodSearch(period)}`}>
              Xem chi tiết ›
            </Link>
            <EntryFilters
              filter={filter}
              funds={fundsOf(balances, scope)}
              onChange={(name, value) => {
                changeParams((params) => {
                  setOrDelete(params, name, value)
                })
              }}
            />
          </>
        )}
      </ScreenStateView>
      <FundEntryList filter={filter} today={today} />
      <Link
        className="button-primary full-width sticky-action list-page-action"
        to={newFundEntryPath}
      >
        <span aria-hidden="true">+ </span>Tạo phiếu
      </Link>
    </div>
  )
}

interface EntryFiltersProps {
  filter: FundEntryListFilter
  funds: readonly FundSummary[]
  onChange: (paramName: string, value: string) => void
}

function EntryFilters({ filter, funds, onChange }: EntryFiltersProps) {
  return (
    <div className="cashbook-filters">
      <div className="field">
        <label className="visually-hidden" htmlFor="cashbook-kind">
          Lọc loại giao dịch
        </label>
        <select
          id="cashbook-kind"
          className="text-input"
          value={filter.kind ?? ''}
          onChange={(event) => {
            onChange(cashbookParams.kind, event.target.value)
          }}
        >
          <option value="">Mọi loại giao dịch</option>
          {fundEntryKinds.map((kind: FundEntryKind) => (
            <option key={kind} value={kind}>
              {fundEntryKindLabel(kind)}
            </option>
          ))}
        </select>
      </div>
      {funds.length > 1 && (
        <div className="field">
          <label className="visually-hidden" htmlFor="cashbook-fund">
            Lọc theo quỹ
          </label>
          <select
            id="cashbook-fund"
            className="text-input"
            value={filter.fundId ?? ''}
            onChange={(event) => {
              onChange(cashbookParams.fundId, event.target.value)
            }}
          >
            <option value="">Mọi quỹ</option>
            {funds.map((fund) => (
              <option key={fund.id} value={fund.id}>
                {fund.name}
              </option>
            ))}
          </select>
        </div>
      )}
    </div>
  )
}

function FundEntryList({ filter, today }: { filter: FundEntryListFilter; today: string }) {
  const listQuery = useFundEntryList(filter)
  return (
    <>
      <ScreenStateView
        state={queryScreenState(listQuery, (data) =>
          data.pages.every((page) => page.items.length === 0),
        )}
        emptyMessage="Không có giao dịch trong thời gian này"
        onRetry={() => {
          void listQuery.refetch()
        }}
      >
        {(data) => (
          <div className="cashbook-days">
            {groupByDay(data.pages.flatMap((page) => page.items)).map((group) => (
              <section key={group.date} aria-label={dayHeading(group.date, today)}>
                <h2 className="cashbook-day-heading">{dayHeading(group.date, today)}</h2>
                <ul className="cashbook-rows">
                  {group.items.map((entry) => (
                    <li key={entry.id}>
                      <FundEntryRow entry={entry} />
                    </li>
                  ))}
                </ul>
              </section>
            ))}
          </div>
        )}
      </ScreenStateView>
      {listQuery.hasNextPage && (
        <button
          type="button"
          className="button full-width"
          disabled={listQuery.isFetchingNextPage}
          onClick={() => {
            void listQuery.fetchNextPage()
          }}
        >
          {listQuery.isFetchingNextPage ? 'Đang tải...' : 'Xem thêm'}
        </button>
      )}
    </>
  )
}

/**
 * Nội dung, giờ, người tạo, mã phiếu, quỹ, số tiền (M12). Phiếu của hoá đơn mở M09, phiếu khác mở chi tiết phiếu.
 * Phiếu đã huỷ gạch ngang (F27); chuyển quỹ trong tab hiện xám, ghi "không tính thu/chi".
 */
function FundEntryRow({ entry }: { entry: FundEntryListItem }) {
  const isCancelled = entry.status === 'CANCELLED'
  const amountClass = entry.direction === 'IN' ? 'positive-amount' : 'negative-amount'
  const rowClass = [
    'cashbook-row',
    entry.isInternalTransfer && 'cashbook-row-muted',
    isCancelled && 'cashbook-row-cancelled',
  ]
    .filter(Boolean)
    .join(' ')
  const meta = [formatTime(entry.occurredAt), entry.createdByName, entry.code, entry.fundName]
  return (
    <Link
      className={rowClass}
      to={entry.orderId === null ? fundEntryDetailPath(entry.id) : orderDetailPath(entry.orderId)}
    >
      <span className="cashbook-row-text">{entry.description}</span>
      <span className={`amount cashbook-row-amount ${amountClass}`}>
        {signedAmount(entry.direction, entry.amount)}
      </span>
      <span className="note cashbook-row-meta">{meta.join(' · ')}</span>
      {entry.isInternalTransfer && (
        <span className="note cashbook-row-meta">Chuyển quỹ, không tính thu/chi</span>
      )}
      {isCancelled && <span className="note cashbook-row-meta">Đã huỷ</span>}
    </Link>
  )
}

function balanceOf(balances: CashbookBalances, scope: FundScope): BalanceSummary {
  switch (scope) {
    case 'CASH':
      return balances.cash
    case 'BANK_ACCOUNTS':
      return balances.bankAccounts
    case 'TOTAL':
      return balances.total
  }
}

function fundsOf(balances: CashbookBalances, scope: FundScope): FundSummary[] {
  const funds = balances.funds.map((item) => item.fund)
  switch (scope) {
    case 'CASH':
      return funds.filter((fund) => fund.kind === 'CASH')
    case 'BANK_ACCOUNTS':
      return funds.filter((fund) => fund.kind === 'BANK_ACCOUNT')
    case 'TOTAL':
      return funds
  }
}

interface EntryDayGroup {
  readonly date: string
  readonly items: FundEntryListItem[]
}

// Giữ thứ tự máy chủ trả: mới nhất trước
function groupByDay(items: readonly FundEntryListItem[]): EntryDayGroup[] {
  const groups: EntryDayGroup[] = []
  for (const item of items) {
    const date = vietnamDateOf(new Date(item.occurredAt))
    const last = groups.at(-1)
    if (last?.date === date) {
      last.items.push(item)
    } else {
      groups.push({ date, items: [item] })
    }
  }
  return groups
}

function idParam(text: string | null): number | null {
  if (text === null || text === '') {
    return null
  }
  const value = Number(text)
  return Number.isInteger(value) && value > 0 ? value : null
}

function setOrDelete(params: URLSearchParams, name: string, value: string) {
  if (value === '') {
    params.delete(name)
    return
  }
  params.set(name, value)
}
