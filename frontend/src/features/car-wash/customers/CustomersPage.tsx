import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { useSession } from '../../auth/session'
import { canManageCarWash } from '../../auth/userRole'
import { formatDate, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { backToMore } from '../../../shared/morePage'
import { PageHeader } from '../../../shared/PageHeader'
import { SearchIcon } from '../../../shared/SearchIcon'
import { PagedListFooter } from '../../../shared/PagedListFooter'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useDebouncedValue } from '../../../shared/useDebouncedValue'
import type { CustomerFilter, CustomerListFilter, CustomerSummary } from './customersApi'
import { CustomerSheet } from './CustomerSheet'
import { CustomerLabels } from './CustomerLabels'
import { useCustomerList } from './useCustomers'
import { ExportButton } from '../exports/ExportButton'
import './customers.css'
import { maxSearchLength } from '../common/listSearch'

// Gõ xong mới tìm, không gọi máy chủ sau mỗi chữ
const searchDelayMs = 400

const filters: readonly { filter: CustomerFilter; label: string }[] = [
  { filter: 'ALL', label: 'Tất cả' },
  { filter: 'OWING', label: 'Đang nợ' },
]

/** M21: tìm khách, lọc Tất cả / Đang nợ, tổng nợ (chủ tiệm), thêm khách (F40, F43). */
export function CustomersPage() {
  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState<CustomerFilter>('ALL')
  const [isAdding, setIsAdding] = useState(false)
  const { user } = useSession()
  const isOwner = canManageCarWash(user.role)
  const navigate = useNavigate()
  const listFilter: CustomerListFilter = {
    search: useDebouncedValue(search, searchDelayMs),
    filter,
  }

  return (
    <div className="customers-page list-page">
      {/* Thu ngân có mục Khách hàng ở menu dưới nên không cần quay lại; Xuất chỉ chủ tiệm */}
      <PageHeader
        title="Khách hàng"
        back={isOwner ? backToMore : undefined}
        actions={
          isOwner && (
            <ExportButton
              title="Công nợ"
              target={{ report: 'debts', params: {} }}
              filterLines={['Mọi khách còn nợ, tại lúc xuất']}
            />
          )
        }
      />
      <div className="filter-row">
        <div className="search-field">
          <SearchIcon />
          <label className="visually-hidden" htmlFor="customers-search">
            Tìm khách
          </label>
          <input
            id="customers-search"
            className="text-input"
            type="search"
            maxLength={maxSearchLength}
            value={search}
            placeholder="Tìm tên, số điện thoại, biển số..."
            autoComplete="off"
            onChange={(event) => {
              setSearch(event.target.value)
            }}
          />
        </div>
        <div
          className="filter-buttons filter-segments filter-row-side"
          role="group"
          aria-label="Lọc khách"
        >
          {filters.map((candidate) => (
            <button
              key={candidate.filter}
              type="button"
              className="filter-button"
              aria-pressed={candidate.filter === filter}
              onClick={() => {
                setFilter(candidate.filter)
              }}
            >
              {candidate.label}
            </button>
          ))}
        </div>
      </div>
      <CustomerList filter={listFilter} />
      <button
        type="button"
        className="button-primary full-width sticky-action list-page-action"
        onClick={() => {
          setIsAdding(true)
        }}
      >
        + Thêm khách
      </button>
      {isAdding && (
        <CustomerSheet
          customer={null}
          onSaved={(customerId) => {
            void navigate(String(customerId))
          }}
          onClose={() => {
            setIsAdding(false)
          }}
        />
      )}
    </div>
  )
}

function CustomerList({ filter }: { filter: CustomerListFilter }) {
  const { user } = useSession()
  const list = useCustomerList(filter)
  const totalDebt = list.firstPage?.totalDebt ?? null

  return (
    <>
      {/* Tổng nợ chỉ chủ tiệm (M21); máy chủ cũng chỉ gửi cho chủ tiệm */}
      {canManageCarWash(user.role) && totalDebt !== null && (
        <dl className="total-card">
          <div>
            <dt>Tổng nợ</dt>
            <dd className="amount danger-amount">{formatMoney(totalDebt)}</dd>
          </div>
        </dl>
      )}
      <ScreenStateView
        state={list.state}
        emptyMessage={emptyMessageOf(filter)}
        onRetry={list.retry}
      >
        {(customers) => (
          <>
            {/* Tiêu đề cột chỉ có trên máy tính, để mắt dò; trình đọc màn hình đọc đủ chữ trong từng dòng (B3) */}
            <div className="list-columns-header customer-columns" aria-hidden="true">
              <span>Khách hàng</span>
              <span>Số điện thoại</span>
              <span>Biển số</span>
              <span />
              <span>Còn nợ</span>
            </div>
            <ul ref={list.listRef} className="card-rows">
              {customers.map((customer) => (
                <li key={customer.id}>
                  <CustomerRow customer={customer} />
                </li>
              ))}
            </ul>
          </>
        )}
      </ScreenStateView>
      <PagedListFooter list={list} itemName="khách" />
    </>
  )
}

/** Tên, số điện thoại, biển số, còn nợ, ngày nợ cũ nhất (M21). */
function CustomerRow({ customer }: { customer: CustomerSummary }) {
  return (
    <Link className="customer-row" to={String(customer.id)}>
      <span className="customer-row-name">{customer.name}</span>
      {/* Điện thoại: một dòng nối bằng dấu ·; máy tính: mỗi phần một cột */}
      <span className="note customer-row-contact">
        <span className="customer-row-phone">{customer.phone}</span>
        {customer.phone && customer.licensePlate && <span className="list-separator"> · </span>}
        <span className="customer-row-plate">{customer.licensePlate}</span>
      </span>
      {customer.remainingDebt > 0 && (
        <span className="customer-debt">
          <span className="visually-hidden">Còn nợ </span>
          {formatMoney(customer.remainingDebt)}
          {customer.oldestDebtAt !== null && (
            <span className="customer-debt-since">
              {' '}
              <span className="wide-only">· </span>từ{' '}
              {formatDate(vietnamDateOf(new Date(customer.oldestDebtAt)))}
            </span>
          )}
        </span>
      )}
      <CustomerLabels customer={customer} />
    </Link>
  )
}

function emptyMessageOf(filter: CustomerListFilter): string {
  const search = filter.search.trim()
  if (search !== '') {
    return `Không tìm thấy "${search}"`
  }
  return filter.filter === 'OWING' ? 'Không có khách nào đang nợ' : 'Chưa có khách hàng'
}
