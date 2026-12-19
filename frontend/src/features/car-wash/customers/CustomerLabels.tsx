import type { CustomerSummary } from './customersApi'

/** Nhãn có chữ, không chỉ dựa vào màu (8.1). */
export function CustomerLabels({ customer }: { customer: CustomerSummary }) {
  if (!customer.canOweDebt && customer.isActive) {
    return null
  }
  return (
    <span className="customer-labels">
      {customer.canOweDebt && <span className="status-chip status-chip-primary">Được nợ</span>}
      {!customer.isActive && <span className="status-chip">Ngừng dùng</span>}
    </span>
  )
}
