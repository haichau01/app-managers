import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useDebouncedValue } from '../../../shared/useDebouncedValue'
import type { CustomerSummary } from './customersApi'
import { CustomerSheet } from './CustomerSheet'
import { CustomerLabels } from './CustomerLabels'
import { useCustomerList } from './useCustomers'
import './customers.css'

// Gõ xong mới tìm, không gọi máy chủ sau mỗi chữ
const searchDelayMs = 400

/**
 * M21 phần không nợ ở giai đoạn 2 (F40): tìm khách, thêm khách. Lọc Đang nợ, tổng nợ, thu nợ có ở giai đoạn 3.
 */
export function CustomersPage() {
  const [search, setSearch] = useState('')
  const listQuery = useCustomerList(useDebouncedValue(search, searchDelayMs))
  const [isAdding, setIsAdding] = useState(false)
  const navigate = useNavigate()

  return (
    <div className="customers-page">
      <PageHeading title="Khách hàng" />
      <div className="field">
        <label className="visually-hidden" htmlFor="customers-search">
          Tìm khách
        </label>
        <input
          id="customers-search"
          className="text-input"
          type="search"
          value={search}
          placeholder="Tìm tên, số điện thoại, biển số..."
          autoComplete="off"
          onChange={(event) => {
            setSearch(event.target.value)
          }}
        />
      </div>
      <ScreenStateView
        state={queryScreenState(listQuery, (customers) => customers.length === 0)}
        emptyMessage={
          search.trim() === '' ? 'Chưa có khách hàng' : `Không tìm thấy "${search.trim()}"`
        }
        onRetry={() => {
          void listQuery.refetch()
        }}
      >
        {(customers) => <CustomerList customers={customers} />}
      </ScreenStateView>
      <button
        type="button"
        className="button-primary full-width sticky-action"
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

function CustomerList({ customers }: { customers: readonly CustomerSummary[] }) {
  return (
    <ul className="customer-rows">
      {customers.map((customer) => (
        <li key={customer.id}>
          <Link className="customer-row" to={String(customer.id)}>
            <span className="customer-row-name">{customer.name}</span>
            <span className="note">
              {[customer.phone, customer.licensePlate].filter(Boolean).join(' · ')}
            </span>
            <CustomerLabels customer={customer} />
          </Link>
        </li>
      ))}
    </ul>
  )
}
