import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { useSession } from '../../../auth/session'
import { canManageCarWash } from '../../../auth/userRole'
import {
  formatDate,
  formatDateTime,
  formatTime,
  vietnamDateOf,
} from '../../../../shared/format/dateTime'
import { formatMoney } from '../../../../shared/format/money'
import { PageHeading } from '../../../../shared/PageHeading'
import { SyncLink } from '../../offline-sync/SyncLink'
import { SearchIcon } from '../../../../shared/SearchIcon'
import { PeriodPicker } from '../../../../shared/period/PeriodPicker'
import {
  periodFromParams,
  dayHeading,
  presetPeriod,
  writePeriodParams,
  type Period,
} from '../../../../shared/period/period'
import { PagedListFooter } from '../../../../shared/PagedListFooter'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { useDebouncedValue } from '../../../../shared/useDebouncedValue'
import { useNoticeFromPreviousPage } from '../../../../shared/useNoticeFromPreviousPage'
import { groupByDay, listTimeOf } from '../domain/orderListGroups'
import type { OrderListFilter, OrderListItem, OrderListPage, OrderListTab } from '../salesApi'
import { orderDetailPath } from '../salesPaths'
import { useOrderCount, useOrderList, usePaymentOptions } from './salesQueries'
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
  const isOwner = canManageCarWash(user.role)
  const tab = tabs.find((candidate) => candidate.tab === searchParams.get('tab')) ?? tabs[0]
  const period = isOwner ? periodFromParams(searchParams, today) : presetPeriod('TODAY', today)
  const filter: OrderListFilter = {
    tab: tab?.tab ?? 'INVOICES',
    from: period.from,
    to: period.to,
    search: searchParams.get('q') ?? '',
    paymentMethodId: numberParam(searchParams.get('method')),
    isOwingOnly: tab?.tab === 'INVOICES' && searchParams.get('owing') === '1',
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
      {/* Máy tính: ô tìm và nút Chờ đồng bộ một hàng trên cùng như M11; lọc ở cột trái, tab và bảng bên phải (M08) */}
      <div className="orders-toolbar">
        <SearchField
          initialText={filter.search}
          onSearch={(text) => {
            changeParams((params) => {
              setOrDelete(params, 'q', text.trim())
            })
          }}
        />
        <SyncLink />
      </div>
      <div className="orders-sidebar">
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
          {filter.tab === 'INVOICES' && (
            <button
              type="button"
              className="filter-button"
              aria-pressed={filter.isOwingOnly}
              onClick={() => {
                changeParams((params) => {
                  setOrDelete(params, 'owing', filter.isOwingOnly ? '' : '1')
                })
              }}
            >
              Còn nợ
            </button>
          )}
        </div>
      </div>
      <div className="orders-main">
        <div className="filter-buttons filter-segments" role="group" aria-label="Loại đơn">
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
  const count = useOrderCount({
    ...filter,
    tab: 'DRAFTS',
    search: '',
    paymentMethodId: null,
    isOwingOnly: false,
  }).data
  return <>{count === undefined || count === 0 ? 'Đang chờ' : `Đang chờ (${String(count)})`}</>
}

interface OrderListProps {
  filter: OrderListFilter
  today: string
  emptyMessage: string
}

function OrderList({ filter, today, emptyMessage }: OrderListProps) {
  const list = useOrderList(filter)
  const openDraft = useOpenDraft()

  function rowOf(item: OrderListItem, timeText: string) {
    return (
      <li key={item.id}>
        <OrderRow
          item={item}
          tab={filter.tab}
          timeText={timeText}
          onOpenDraft={() => {
            openDraft.request(item.id)
          }}
        />
      </li>
    )
  }

  return (
    <>
      {list.firstPage && <OrderListSummaryView page={list.firstPage} tab={filter.tab} />}
      <OpenDraftPrompt openDraft={openDraft} />
      <ScreenStateView state={list.state} emptyMessage={emptyMessage} onRetry={list.retry}>
        {(items) =>
          list.isDesktop ? (
            // Máy tính: mỗi đơn một hàng có ngày giờ, không có tiêu đề ngày, để vừa một màn (8.4)
            <div className="order-table">
              <OrderColumnsHeader tab={filter.tab} />
              <ul ref={list.listRef} className="order-rows" aria-label="Danh sách đơn">
                {items.map((item) => rowOf(item, formatDateTime(listTimeOf(item, filter.tab))))}
              </ul>
            </div>
          ) : (
            <div className="order-days">
              {groupByDay(items, filter.tab).map((group) => (
                <section key={group.date} aria-label={dayHeading(group.date, today)}>
                  <h2 className="order-day-heading">{dayHeading(group.date, today)}</h2>
                  <ul className="order-rows">
                    {group.items.map((item) =>
                      rowOf(item, formatTime(listTimeOf(item, filter.tab))),
                    )}
                  </ul>
                </section>
              ))}
            </div>
          )
        }
      </ScreenStateView>
      <PagedListFooter list={list} itemName="đơn" />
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
          {summary.remainingDebtAmount > 0 && (
            <div>
              <dt>Trong đó còn nợ</dt>
              <dd className="amount danger-amount">{formatMoney(summary.remainingDebtAmount)}</dd>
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

// Tiêu đề cột chỉ có trên máy tính, cùng lưới với dòng đơn (8.4)
const extrasColumnTitles: Readonly<Record<OrderListTab, string>> = {
  INVOICES: 'Hình thức',
  DRAFTS: '',
  CANCELLED: 'Huỷ',
}

function OrderColumnsHeader({ tab }: { tab: OrderListTab }) {
  return (
    <div className="order-columns-header" aria-hidden="true">
      <span>Mã</span>
      <span>Ngày giờ</span>
      <span>Khách</span>
      <span>{extrasColumnTitles[tab]}</span>
      <span className="amount">Số tiền</span>
    </div>
  )
}

interface OrderRowProps {
  item: OrderListItem
  tab: OrderListTab
  /** Giờ (điện thoại, đã có tiêu đề ngày) hoặc ngày giờ (máy tính). */
  timeText: string
  onOpenDraft: () => void
}

/** Mã, giờ, khách, biển số, số tiền, hình thức (M08). Đơn đang chờ mở vào giỏ hàng M04, đơn khác mở M09. */
function OrderRow({ item, tab, timeText, onOpenDraft }: OrderRowProps) {
  const customer = [item.customerName ?? 'Khách lẻ', item.licensePlate].filter(Boolean).join(' · ')
  // Hình thức và thông tin huỷ chung một ô, để trên máy tính mọi hàng cao bằng nhau (8.4)
  const extras = [
    item.paymentMethodNames.join(' + '),
    tab === 'CANCELLED' && item.completedAt
      ? `Ngày bán ${formatDate(vietnamDateOf(new Date(item.completedAt)))}`
      : '',
    tab === 'CANCELLED' && item.cancelReason ? `Lý do: ${item.cancelReason}` : '',
  ].filter((text) => text !== '')
  const content = (
    <>
      <span className="order-row-code">{item.invoiceCode ?? item.orderCode}</span>
      <span className="amount order-row-amount">{formatMoney(item.amountDue)}</span>
      {/* Điện thoại: giờ · khách một dòng; máy tính: hai cột riêng */}
      <span className="note order-row-meta order-row-when-who">
        <span className="order-row-time">{timeText}</span>
        <span className="order-row-separator"> · </span>
        <span className="order-row-customer">{customer}</span>
      </span>
      {(extras.length > 0 || item.remainingDebt > 0) && (
        <span className="note order-row-meta order-row-extra">
          {extras.join(' · ')}
          {/* Còn nợ chữ đỏ, kèm chữ nói rõ ý nghĩa (M08; 8.1) */}
          {item.remainingDebt > 0 && (
            <span className="danger-amount">
              {extras.length > 0 ? ' · ' : ''}Còn nợ {formatMoney(item.remainingDebt)}
            </span>
          )}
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
