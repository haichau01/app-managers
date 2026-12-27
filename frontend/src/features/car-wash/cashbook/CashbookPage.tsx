import { Link, useSearchParams } from 'react-router'
import { formatDateTime, formatTime, vietnamDateOf } from '../../../shared/format/dateTime'
import { PageHeader } from '../../../shared/PageHeader'
import { PeriodPicker } from '../../../shared/period/PeriodPicker'
import {
  periodFromParams,
  dayHeading,
  periodSearch,
  writePeriodParams,
  type Period,
} from '../../../shared/period/period'
import { PagedListFooter } from '../../../shared/PagedListFooter'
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
import { FundReportExportButton } from './FundReportExportButton'
import { useBalances, useFundEntryList } from './useCashbook'
import './cashbook.css'

const scopes: readonly { scope: FundScope; label: string }[] = [
  { scope: 'CASH', label: 'Tiền mặt' },
  { scope: 'BANK_ACCOUNTS', label: 'Ngân hàng' },
  { scope: 'TOTAL', label: 'Tổng quỹ' },
]

/**
 * M12: tiền vào, ra và còn lại theo kỳ (F25), chỉ chủ tiệm. Bốn số tổng lấy từ số dư, nên lọc loại hay quỹ chỉ đổi
 * danh sách giao dịch. Xuất mở M19 với cùng thời gian (F29).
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

  const balancesLink = `${fundBalancesPath}?${periodSearch(period)}`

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
      <PageHeader
        title="Sổ quỹ"
        actions={
          <>
            <Link className="button wide-only" to={balancesLink}>
              Số dư các quỹ
            </Link>
            <FundReportExportButton period={period} />
          </>
        }
      />
      <p className="form-success" role="status">
        {notice}
      </p>
      <div className="cashbook-toolbar">
        <PeriodPicker
          period={period}
          today={today}
          onChange={(next: Period) => {
            changeParams((params) => {
              writePeriodParams(params, next)
            })
          }}
        />
        <div className="filter-buttons filter-segments" role="group" aria-label="Quỹ">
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
            <BalanceView balance={balanceOf(balances, scope)}>
              <Link className="cashbook-balance-link narrow-only" to={balancesLink}>
                Xem chi tiết các quỹ ›
              </Link>
            </BalanceView>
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
        className="button-primary full-width sticky-action list-page-action cashbook-new-entry"
        to={newFundEntryPath}
      >
        Tạo phiếu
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
      <h2 className="wide-only">Giao dịch</h2>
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
  const list = useFundEntryList(filter)
  return (
    <>
      <ScreenStateView
        state={list.state}
        emptyMessage="Không có giao dịch trong thời gian này"
        onRetry={list.retry}
      >
        {(entries) =>
          list.isDesktop ? (
            // Máy tính: mỗi giao dịch một hàng có ngày giờ, không có tiêu đề ngày, để vừa một màn (8.4)
            // Không bọc thêm thẻ: đo số dòng cần danh sách và thanh chuyển trang cùng một cha
            <>
              {/* Tiêu đề cột chỉ để mắt dò; trình đọc màn hình đọc đủ chữ trong từng dòng */}
              <div
                className={desktopTableClass(
                  entries,
                  'cashbook-row cashbook-table-head list-columns-header',
                )}
                aria-hidden="true"
              >
                <span>Ngày giờ</span>
                <span>Nội dung</span>
                <span>Mã phiếu</span>
                <span>Người tạo</span>
                <span>Quỹ</span>
                <span className="cashbook-column-status">Ghi chú</span>
                <span>Số tiền</span>
              </div>
              <ul
                ref={list.listRef}
                className={desktopTableClass(entries, 'cashbook-rows card-rows')}
                aria-label="Giao dịch"
              >
                {entries.map((entry) => (
                  <li key={entry.id}>
                    <FundEntryRow
                      entry={entry}
                      timeText={formatDateTime(entry.occurredAt)}
                      showsFund
                    />
                  </li>
                ))}
              </ul>
            </>
          ) : (
            <div className="cashbook-days">
              {groupByDay(entries).map((group) => (
                <section key={group.date} aria-label={dayHeading(group.date, today)}>
                  <h2 className="section-label">{dayHeading(group.date, today)}</h2>
                  <ul className="cashbook-rows card-rows">
                    {group.items.map((entry) => (
                      <li key={entry.id}>
                        <FundEntryRow
                          entry={entry}
                          timeText={formatTime(entry.occurredAt)}
                          // Tab Tiền mặt chỉ có một quỹ, ghi lại chỉ làm dòng dài thêm
                          showsFund={filter.scope !== 'CASH'}
                        />
                      </li>
                    ))}
                  </ul>
                </section>
              ))}
            </div>
          )
        }
      </ScreenStateView>
      <PagedListFooter list={list} itemName="giao dịch" />
    </>
  )
}

/**
 * Nội dung, giờ, người tạo, mã phiếu, quỹ, số tiền (M12). Phiếu của hoá đơn mở M09, phiếu khác mở chi tiết phiếu.
 * Phiếu đã huỷ gạch ngang (F27); chuyển quỹ trong tab hiện xám, ghi "không tính thu/chi".
 */
function FundEntryRow({
  entry,
  timeText,
  showsFund,
}: {
  entry: FundEntryListItem
  timeText: string
  showsFund: boolean
}) {
  const isCancelled = entry.status === 'CANCELLED'
  // Tiền ra không tô đỏ: dấu − đã đủ rõ, đỏ dành cho số âm và lỗi (bản thiết kế M12)
  const amountClass = entry.direction === 'IN' ? 'positive-amount' : ''
  const rowClass = [
    'cashbook-row',
    entry.isInternalTransfer && 'cashbook-row-muted',
    isCancelled && 'cashbook-row-cancelled',
  ]
    .filter(Boolean)
    .join(' ')
  const statusNotes = [
    entry.isInternalTransfer && 'Chuyển quỹ, không tính thu/chi',
    isCancelled && 'Đã huỷ',
  ].filter(Boolean)
  return (
    <Link
      className={rowClass}
      to={entry.orderId === null ? fundEntryDetailPath(entry.id) : orderDetailPath(entry.orderId)}
    >
      <span className="cashbook-row-text">{entry.description}</span>
      <span className={`amount cashbook-row-amount ${amountClass}`}>
        {signedAmount(entry.direction, entry.amount)}
      </span>
      {/* Điện thoại: một dòng nối bằng dấu ·; máy tính: mỗi phần một cột */}
      <span className="note cashbook-row-meta cashbook-row-details">
        <span className="cashbook-row-time">{timeText}</span>
        <span className="cashbook-row-separator"> · </span>
        <span className="cashbook-row-creator">{entry.createdByName}</span>
        <span className="cashbook-row-separator"> · </span>
        <span className="cashbook-row-code">{entry.code}</span>
        {showsFund && (
          <>
            <span className="cashbook-row-separator"> · </span>
            <span className="cashbook-row-fund">{entry.fundName}</span>
          </>
        )}
      </span>
      {statusNotes.length > 0 && (
        <span className="note cashbook-row-meta cashbook-row-status">
          {statusNotes.join(' · ')}
        </span>
      )}
    </Link>
  )
}

// Cột Ghi chú chỉ có khi trong trang có phiếu chuyển quỹ hoặc đã huỷ
function desktopTableClass(entries: readonly FundEntryListItem[], className: string): string {
  const hasStatusNotes = entries.some(
    (entry) => entry.isInternalTransfer || entry.status === 'CANCELLED',
  )
  return hasStatusNotes ? `${className} cashbook-table-with-notes` : className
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
