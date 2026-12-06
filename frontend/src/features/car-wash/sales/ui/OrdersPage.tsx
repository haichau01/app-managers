import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { useSession } from '../../../auth/session'
import { formatDate, formatTime, vietnamDateOf } from '../../../../shared/format/dateTime'
import { formatMoney } from '../../../../shared/format/money'
import { PageHeading } from '../../../../shared/PageHeading'
import { SearchIcon } from '../../../../shared/SearchIcon'
import { PeriodPicker } from '../../../../shared/period/PeriodPicker'
import {
  periodFromParams,
  dayHeading,
  presetPeriod,
  writePeriodParams,
  type Period,
} from '../../../../shared/period/period'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { useDebouncedValue } from '../../../../shared/useDebouncedValue'
import { useNoticeFromPreviousPage } from '../../../../shared/useNoticeFromPreviousPage'
import { groupByDay, listTimeOf } from '../domain/orderListGroups'
import type { OrderListFilter, OrderListItem, OrderListPage, OrderListTab } from '../salesApi'
import { orderDetailPath } from '../salesPaths'
import { useOrderList, usePaymentOptions } from './salesQueries'
import { OpenDraftPrompt } from './OpenDraftPrompt'
import { useOpenDraft } from './useOpenDraft'
import './orders.css'
import { maxSearchLength } from '../../common/listSearch'

const tabs: readonly { tab: OrderListTab; label: string; emptyMessage: string }[] = [
  { tab: 'INVOICES', label: 'Hoá đơn', emptyMessage: 'Không có hoá đơn trong thời gian này' },
  { tab: 'DRAFTS', label: 'Đang chờ', emptyMessage: 'Không có đơn đang chờ' },
  { tab: 'CANCELLED', label: 'Đã huỷ', emptyMessage: 'Không có đơn đã huỷ trong thời gian này' },
]

// Gõ xong mới tìm, không gọi máy chủ sau mỗi chữ
const searchDelayMs = 400

/** M08: đơn và tổng doanh thu theo ngày (F21, F22). Thu ngân chỉ xem hôm nay; máy chủ cũng chặn (bảng 2.2). */
export function OrdersPage() {
  const { user } = useSession()
  const [searchParams, setSearchParams] = useSearchParams()
  const [notice] = useNoticeFromPreviousPage()
  const today = vietnamDateOf(new Date())
  const isOwner = user.role === 'OWNER'
  const tab = tabs.find((candidate) => candidate.tab === searchParams.get('tab')) ?? tabs[0]
  const period = isOwner ? periodFromParams(searchParams, today) : presetPeriod('TODAY', today)
  const filter: OrderListFilter = {
    tab: tab?.tab ?? 'INVOICES',
    from: period.from,
    to: period.to,
    search: searchParams.get('q') ?? '',
    paymentMethodId: numberParam(searchParams.get('method')),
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
    <div className="orders-page">
      {/* Tạo đơn đã có ở menu (nút + giữa menu dưới); wireframe M08 không có nút này ở đầu trang */}
      {/* Máy tính: menu trên đã tô đậm trang đang mở, bỏ chữ tiêu đề cho gọn */}
      <PageHeading title="Đơn hàng" className="visually-hidden-on-desktop" />
      <p className="form-success" role="status">
        {notice}
      </p>
      <SearchField
        initialText={filter.search}
        onSearch={(text) => {
          changeParams((params) => {
            setOrDelete(params, 'q', text.trim())
          })
        }}
      />
      <div className="orders-filters">
        {isOwner ? (
          <PeriodPicker
            period={period}
            today={today}
            onChange={(next: Period) => {
              changeParams((params) => {
                writePeriodParams(params, next)
              })
            }}
          />
        ) : (
          <p className="orders-fixed-period">Hôm nay {formatDate(today)}</p>
        )}
        <PaymentMethodFilter
          value={filter.paymentMethodId}
          onChange={(methodId) => {
            changeParams((params) => {
              setOrDelete(params, 'method', methodId === null ? '' : String(methodId))
            })
          }}
        />
      </div>
      <div className="filter-buttons" role="group" aria-label="Loại đơn">
        {tabs.map((candidate) => (
          <button
            key={candidate.tab}
            type="button"
            className="filter-button"
            aria-pressed={candidate.tab === filter.tab}
            onClick={() => {
              changeParams((params) => {
                params.set('tab', candidate.tab)
              })
            }}
          >
            {candidate.tab === 'DRAFTS' ? <DraftsTabLabel filter={filter} /> : candidate.label}
          </button>
        ))}
      </div>
      <OrderList filter={filter} today={today} emptyMessage={tab?.emptyMessage ?? ''} />
    </div>
  )
}

function SearchField({
  initialText,
  onSearch,
}: {
  initialText: string
  onSearch: (text: string) => void
}) {
  const [text, setText] = useState(initialText)
  const debouncedText = useDebouncedValue(text, searchDelayMs)

  // Chỉ gửi khi chữ đã gõ khác chữ đang tìm trên địa chỉ trang, để ghi địa chỉ không gọi lại chính nó
  useEffect(() => {
    if (debouncedText.trim() !== initialText) {
      onSearch(debouncedText)
    }
  }, [debouncedText, initialText, onSearch])

  return (
    <div className="search-field">
      <SearchIcon />
      <label className="visually-hidden" htmlFor="orders-search">
        Tìm đơn
      </label>
      <input
        id="orders-search"
        className="text-input"
        type="search"
        maxLength={maxSearchLength}
        value={text}
        placeholder="Tìm mã, biển số, tên, số điện thoại..."
        autoComplete="off"
        onChange={(event) => {
          setText(event.target.value)
        }}
      />
    </div>
  )
}

function PaymentMethodFilter({
  value,
  onChange,
}: {
  value: number | null
  onChange: (methodId: number | null) => void
}) {
  const optionsQuery = usePaymentOptions()
  const methods = optionsQuery.data?.paymentMethods ?? []
  return (
    <div className="field orders-method-filter">
      <label className="visually-hidden" htmlFor="orders-method">
        Lọc theo hình thức thanh toán
      </label>
      <select
        id="orders-method"
        className="text-input"
        value={value ?? ''}
        onChange={(event) => {
          onChange(numberParam(event.target.value))
        }}
      >
        <option value="">Mọi hình thức</option>
        {methods.map((method) => (
          <option key={method.id} value={method.id}>
            {method.name}
          </option>
        ))}
      </select>
    </div>
  )
}

/** "Đang chờ (2)": số đơn lưu tạm, không theo thời gian (M08). */
function DraftsTabLabel({ filter }: { filter: OrderListFilter }) {
  const draftsQuery = useOrderList({ ...filter, tab: 'DRAFTS', search: '', paymentMethodId: null })
  const count = draftsQuery.data?.pages[0]?.summary.count
  return <>{count === undefined || count === 0 ? 'Đang chờ' : `Đang chờ (${String(count)})`}</>
}

interface OrderListProps {
  filter: OrderListFilter
  today: string
  emptyMessage: string
}

function OrderList({ filter, today, emptyMessage }: OrderListProps) {
  const listQuery = useOrderList(filter)
  const openDraft = useOpenDraft()
  const pages = listQuery.data?.pages ?? []
  const firstPage = pages[0]

  return (
    <>
      {firstPage && <OrderListSummaryView page={firstPage} tab={filter.tab} />}
      <OpenDraftPrompt openDraft={openDraft} />
      <ScreenStateView
        state={queryScreenState(listQuery, (data) =>
          data.pages.every((page) => page.items.length === 0),
        )}
        emptyMessage={emptyMessage}
        onRetry={() => {
          void listQuery.refetch()
        }}
      >
        {(data) => (
          <div className="order-days">
            {groupByDay(
              data.pages.flatMap((page) => page.items),
              filter.tab,
            ).map((group) => (
              <section key={group.date} aria-label={dayHeading(group.date, today)}>
                <h2 className="order-day-heading">{dayHeading(group.date, today)}</h2>
                <ul className="order-rows">
                  {group.items.map((item) => (
                    <li key={item.id}>
                      <OrderRow
                        item={item}
                        tab={filter.tab}
                        onOpenDraft={() => {
                          openDraft.request(item.id)
                        }}
                      />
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

/** Tổng ở trên theo tab (M08); đang tìm hoặc lọc thì ghi "Tổng theo bộ lọc". */
function OrderListSummaryView({ page, tab }: { page: OrderListPage; tab: OrderListTab }) {
  const { summary } = page
  const filteredNote = summary.isFiltered ? ' (tổng theo bộ lọc)' : ''
  switch (tab) {
    case 'INVOICES':
      return (
        <dl className="orders-summary">
          <div>
            <dt>Doanh thu{filteredNote}</dt>
            <dd className="amount">{formatMoney(summary.amount)}</dd>
          </div>
          <div>
            <dt>Số hoá đơn</dt>
            <dd className="amount">{summary.count}</dd>
          </div>
          {summary.paymentMethodAmount !== null && (
            <div>
              <dt>Phần tiền của hình thức đang lọc</dt>
              <dd className="amount">{formatMoney(summary.paymentMethodAmount)}</dd>
            </div>
          )}
        </dl>
      )
    case 'DRAFTS':
      return (
        <dl className="orders-summary">
          <div>
            <dt>Tổng tạm tính, chưa tính doanh thu{filteredNote}</dt>
            <dd className="amount">{formatMoney(summary.amount)}</dd>
          </div>
          <div>
            <dt>Số đơn</dt>
            <dd className="amount">{summary.count}</dd>
          </div>
        </dl>
      )
    case 'CANCELLED':
      return (
        <dl className="orders-summary">
          <div>
            <dt>Số đơn đã huỷ{filteredNote}</dt>
            <dd className="amount">{summary.count}</dd>
          </div>
        </dl>
      )
  }
}

interface OrderRowProps {
  item: OrderListItem
  tab: OrderListTab
  onOpenDraft: () => void
}

/** Mã, giờ, khách, biển số, số tiền, hình thức (M08). Đơn đang chờ mở vào giỏ hàng M04, đơn khác mở M09. */
function OrderRow({ item, tab, onOpenDraft }: OrderRowProps) {
  const customer = [item.customerName ?? 'Khách lẻ', item.licensePlate].filter(Boolean).join(' · ')
  const content = (
    <>
      <span className="order-row-code">{item.invoiceCode ?? item.orderCode}</span>
      <span className="amount order-row-amount">{formatMoney(item.amountDue)}</span>
      <span className="note order-row-meta">
        {formatTime(listTimeOf(item, tab))} · {customer}
      </span>
      {item.paymentMethodNames.length > 0 && (
        <span className="note order-row-meta">{item.paymentMethodNames.join(' + ')}</span>
      )}
      {tab === 'CANCELLED' && (
        <span className="note order-row-meta">
          {item.completedAt &&
            `Ngày bán ${formatDate(vietnamDateOf(new Date(item.completedAt)))}. `}
          {item.cancelReason && `Lý do: ${item.cancelReason}`}
        </span>
      )}
    </>
  )
  if (tab === 'DRAFTS') {
    return (
      <button type="button" className="order-row" onClick={onOpenDraft}>
        {content}
      </button>
    )
  }
  return (
    <Link className="order-row" to={orderDetailPath(item.id)}>
      {content}
    </Link>
  )
}

function numberParam(text: string | null): number | null {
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
