import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { useSession } from '../../auth/session'
import { formatDate, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { PageHeading } from '../../../shared/PageHeading'
import { SearchIcon } from '../../../shared/SearchIcon'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useDebouncedValue } from '../../../shared/useDebouncedValue'
import type { CustomerFilter, CustomerListFilter, CustomerSummary } from './customersApi'
import { CustomerSheet } from './CustomerSheet'
import { CustomerLabels } from './CustomerLabels'
import { useCustomerList } from './useCustomers'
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
  const navigate = useNavigate()
  const listFilter: CustomerListFilter = {
    search: useDebouncedValue(search, searchDelayMs),
    filter,
  }

  return (
    <div className="customers-page list-page">
      {/* Máy tính: menu trên đã tô đậm trang đang mở, bỏ chữ tiêu đề cho gọn */}
      <PageHeading title="Khách hàng" className="visually-hidden-on-desktop" />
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
      <div className="filter-buttons" role="group" aria-label="Lọc khách">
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
  const listQuery = useCustomerList(filter)
  const totalDebt = listQuery.data?.pages[0]?.totalDebt ?? null

  return (
    <>
      {/* Tổng nợ chỉ chủ tiệm (M21); máy chủ cũng chỉ gửi cho chủ tiệm */}
      {user.role === 'OWNER' && totalDebt !== null && (
        <dl className="customer-total">
          <div>
            <dt>Tổng nợ</dt>
            <dd className="amount">{formatMoney(totalDebt)}</dd>
          </div>
        </dl>
      )}
      <ScreenStateView
        state={queryScreenState(listQuery, (data) =>
          data.pages.every((page) => page.items.length === 0),
        )}
        emptyMessage={emptyMessageOf(filter)}
        onRetry={() => {
          void listQuery.refetch()
        }}
      >
        {(data) => (
          <ul className="customer-rows">
            {data.pages
              .flatMap((page) => page.items)
              .map((customer) => (
                <li key={customer.id}>
                  <CustomerRow customer={customer} />
                </li>
              ))}
          </ul>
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

/** Tên, số điện thoại, biển số, còn nợ, ngày nợ cũ nhất (M21). */
function CustomerRow({ customer }: { customer: CustomerSummary }) {
  return (
    <Link className="customer-row" to={String(customer.id)}>
      <span className="customer-row-name">{customer.name}</span>
      <span className="note">
        {[customer.phone, customer.licensePlate].filter(Boolean).join(' · ')}
      </span>
      {customer.remainingDebt > 0 && (
        <span className="customer-debt">
          Còn nợ {formatMoney(customer.remainingDebt)}
          {customer.oldestDebtAt !== null &&
            ` · từ ${formatDate(vietnamDateOf(new Date(customer.oldestDebtAt)))}`}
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
