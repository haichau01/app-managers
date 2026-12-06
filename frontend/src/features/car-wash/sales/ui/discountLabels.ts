import { formatDecimal, formatMoney } from '../../../../shared/format/money'
import type { DraftLineDiscount, DraftOrderDiscount } from '../domain/draftOrder'

/** Chữ trên ô giảm giá luôn hiện ở M04: "10%", "10.000đ", "Giá mới 66.667đ", hoặc "0đ". */
export function lineDiscountLabel(discount: DraftLineDiscount | null): string {
  if (discount === null) {
    return '0đ'
  }
  switch (discount.type) {
    case 'AMOUNT':
      return formatMoney(discount.amount)
    case 'PERCENT':
      return `${formatDecimal(discount.percent)}%`
    case 'NEW_PRICE':
      return `Giá mới ${formatMoney(discount.newPrice)}`
  }
}

export function orderDiscountLabel(discount: DraftOrderDiscount | null): string {
  if (discount?.type === 'PERCENT') {
    return `${formatDecimal(discount.percent)}%`
  }
  return ''
}
