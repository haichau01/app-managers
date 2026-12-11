import { useState } from 'react'
import { useSession } from '../../../auth/session'
import { canManageCarWash } from '../../../auth/userRole'
import { formatMoney } from '../../../../shared/format/money'
import { SearchIcon } from '../../../../shared/SearchIcon'
import { useDebouncedValue } from '../../../../shared/useDebouncedValue'
import { customersApi, type CustomerSummary } from '../../customers/customersApi'
import { CustomerSheet } from '../../customers/CustomerSheet'
import { useCustomerSearch } from '../../customers/useCustomers'
import { maxSearchLength } from '../../common/listSearch'

// Gõ xong mới tìm, không gọi máy chủ sau mỗi chữ
const searchDelayMs = 400

interface DebtorPickerProps {
  /** Phần còn thiếu sẽ ghi nợ. */
  shortfall: bigint
  debtor: CustomerSummary | null
  onChange: (debtor: CustomerSummary | null) => void
}

/**
 * M06 Ghi nợ phần còn thiếu: chọn khách hoặc thêm khách mới, hiện nợ cũ và nợ sau đơn này. Thu ngân chỉ chọn được khách
 * "Cho phép nợ" (NT17); máy chủ kiểm tra lại (4.3 bước 6).
 */
export function DebtorPicker({ shortfall, debtor, onChange }: DebtorPickerProps) {
  const { user } = useSession()
  const isOwner = canManageCarWash(user.role)
  const [isAdding, setIsAdding] = useState(false)
  const [isNewCustomerUnloaded, setIsNewCustomerUnloaded] = useState(false)
  const [isNewCustomerUnidentifiable, setIsNewCustomerUnidentifiable] = useState(false)

  if (debtor !== null) {
    return (
      <div className="debtor-selected">
        <span className="payment-part-title">{debtor.name}</span>
        <span className="note">
          {[debtor.phone, debtor.licensePlate].filter(Boolean).join(' · ')}
        </span>
        <dl className="cart-totals">
          <div>
            <dt>Nợ cũ</dt>
            <dd className="amount">{formatMoney(debtor.remainingDebt)}</dd>
          </div>
          <div>
            <dt>Nợ sau đơn này</dt>
            <dd className="amount">{formatMoney(BigInt(debtor.remainingDebt) + shortfall)}</dd>
          </div>
        </dl>
        <button
          type="button"
          className="button"
          onClick={() => {
            onChange(null)
          }}
        >
          Đổi khách
        </button>
      </div>
    )
  }

  return (
    <>
      <DebtorSearch isOwner={isOwner} onChoose={onChange} />
      {isNewCustomerUnloaded && (
        <p className="note" role="status">
          Đã thêm khách nhưng chưa tải được. Gõ tên để tìm và chọn.
        </p>
      )}
      {isNewCustomerUnidentifiable && (
        <p className="note" role="status">
          Đã thêm khách. Muốn ghi nợ, hãy sửa khách để có số điện thoại hoặc biển số.
        </p>
      )}
      {/* Khách thu ngân thêm chưa được phép nợ nên chỉ chủ tiệm thêm khách ở đây */}
      {isOwner && (
        <button
          type="button"
          className="button full-width"
          onClick={() => {
            setIsAdding(true)
          }}
        >
          + Thêm khách mới
        </button>
      )}
      {isAdding && (
        <CustomerSheet
          customer={null}
          onSaved={(customerId) => {
            setIsAdding(false)
            void customersApi.get(customerId).then(
              (customer) => {
                if (isIdentifiable(customer)) {
                  onChange(customer)
                  return
                }
                setIsNewCustomerUnidentifiable(true)
              },
              () => {
                setIsNewCustomerUnloaded(true)
              },
            )
          }}
          onClose={() => {
            setIsAdding(false)
          }}
        />
      )}
    </>
  )
}

function DebtorSearch({
  isOwner,
  onChoose,
}: {
  isOwner: boolean
  onChoose: (debtor: CustomerSummary) => void
}) {
  const [search, setSearch] = useState('')
  const listQuery = useCustomerSearch({
    search: useDebouncedValue(search, searchDelayMs),
    filter: 'ALL',
  })
  // Trang đầu đủ để chọn; không thấy thì gõ thêm để tìm. Khách nợ phải còn dùng và tìm lại được (4.8)
  const choices = (listQuery.data?.items ?? []).filter(
    (customer) => customer.isActive && isIdentifiable(customer) && (isOwner || customer.canOweDebt),
  )

  return (
    <div className="field">
      <label className="field-label" htmlFor="debtor-search">
        Khách nợ <span className="required-mark">*</span>
      </label>
      <div className="search-field">
        <SearchIcon />
        <input
          id="debtor-search"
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
      {!isOwner && <p className="note">Chỉ chọn được khách đã được phép nợ.</p>}
      {listQuery.isError && (
        <p className="form-error" role="alert">
          Chưa tải được danh sách khách.
        </p>
      )}
      {listQuery.isPending && <p className="note">Đang tìm...</p>}
      {listQuery.isSuccess && choices.length === 0 && (
        <p className="note">
          Không có khách phù hợp. Khách nợ cần có số điện thoại hoặc biển số; gõ tên để tìm.
        </p>
      )}
      <ul className="debtor-choices" aria-label="Chọn khách nợ">
        {choices.map((customer) => (
          <li key={customer.id}>
            <button
              type="button"
              className="button full-width debtor-choice"
              onClick={() => {
                onChoose(customer)
              }}
            >
              <span>{customer.name}</span>
              <span className="note">
                {[customer.phone, customer.licensePlate].filter(Boolean).join(' · ')}
                {customer.remainingDebt > 0 && ` · nợ ${formatMoney(customer.remainingDebt)}`}
              </span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  )
}

// 4.8: khách nợ phải có số điện thoại hoặc biển số để tìm lại được; máy chủ báo DEBTOR_NOT_IDENTIFIABLE nếu thiếu
function isIdentifiable(customer: CustomerSummary): boolean {
  return customer.phone !== null || customer.licensePlate !== null
}
