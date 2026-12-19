import type { OrderPrice } from '../../../../calculations/orderPricing'
import { formatDecimal, formatMoney } from '../../../../shared/format/money'
import type { DraftOrder } from '../domain/draftOrder'
import { orderDiscountLabel } from './discountLabels'
import { orderTitleOf } from './orderTitle'

interface CheckoutOrderSummaryProps {
  draft: DraftOrder
  price: OrderPrice
}

/** Cột trái M06 trên máy tính: tóm tắt đơn chỉ để xem; sửa thì quay lại giỏ hàng. Điện thoại ẩn (CSS). */
export function CheckoutOrderSummary({ draft, price }: CheckoutOrderSummaryProps) {
  const contact = [draft.customerName.trim() || 'Khách lẻ', draft.licensePlate, draft.customerPhone]
    .filter((part) => part.trim() !== '')
    .join(' · ')
  return (
    <section className="checkout-summary" aria-label="Tóm tắt đơn">
      <h2 className="checkout-summary-title">{orderTitleOf(draft)}</h2>
      <p className="note">{contact}</p>
      <ul className="checkout-summary-lines">
        {draft.lines.map((line, index) => {
          const linePrice = price.lines[index]
          return (
            <li key={line.key}>
              <span className="checkout-summary-name">{line.productName}</span>
              <span className="amount">{linePrice && formatMoney(linePrice.lineAmount)}</span>
              <span className="note">
                {formatDecimal(line.quantity)}
                {line.unit && ` ${line.unit}`} ×{' '}
                {linePrice && formatMoney(linePrice.discountedPrice)}
              </span>
            </li>
          )
        })}
      </ul>
      <dl className="cart-totals">
        <div>
          <dt>Tổng thành tiền</dt>
          <dd className="amount">{formatMoney(price.totalLineAmount)}</dd>
        </div>
        {price.orderDiscountAmount > 0n && (
          <div>
            <dt>Giảm giá cả đơn {orderDiscountLabel(draft.orderDiscount)}</dt>
            <dd className="amount cart-discount-amount">
              −{formatMoney(price.orderDiscountAmount)}
            </dd>
          </div>
        )}
      </dl>
    </section>
  )
}
