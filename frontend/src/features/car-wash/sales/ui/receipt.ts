import type { OrderPrice } from '../../../../calculations/orderPricing'
import { formatDateTime } from '../../../../shared/format/dateTime'
import { formatDecimal, formatMoney } from '../../../../shared/format/money'
import type { DraftOrder } from '../domain/draftOrder'
import type { OrderDetail } from '../salesApi'

export interface ReceiptRow {
  readonly label: string
  readonly note?: string
  readonly amount: string
}

/** Hoá đơn để xem trước hoặc gửi khách; không có giá vốn, quỹ hay người thu. */
export interface Receipt {
  readonly title: string
  readonly contact: string
  readonly lines: readonly ReceiptRow[]
  readonly totals: readonly ReceiptRow[]
  readonly amountDue: string
  readonly payments: readonly ReceiptRow[]
}

export function receiptOfDraft(draft: DraftOrder, price: OrderPrice): Receipt {
  return {
    title: 'Hoá đơn tạm tính',
    contact: contactOf(draft.customerName, draft.licensePlate, draft.customerPhone),
    lines: draft.lines.map((line, index) => {
      const linePrice = price.lines[index]
      return {
        label: line.productName,
        note: quantityNote(line.quantity, line.unit, linePrice?.discountedPrice ?? 0n),
        amount: formatMoney(linePrice?.lineAmount ?? 0n),
      }
    }),
    totals: discountRows(price.totalLineAmount, price.orderDiscountAmount),
    amountDue: formatMoney(price.amountDue),
    payments: [],
  }
}

export function receiptOfOrder(order: OrderDetail): Receipt {
  return {
    title: `Hoá đơn ${order.invoiceCode ?? order.orderCode} · ${formatDateTime(order.completedAt ?? order.createdAt)}`,
    contact: contactOf(order.customerName, order.licensePlate, order.customerPhone),
    lines: order.lines.map((line) => ({
      label: line.productName,
      note: quantityNote(line.quantity, line.unit, line.discountedPrice),
      amount: formatMoney(line.lineAmount),
    })),
    totals: discountRows(order.totalLineAmount, order.orderDiscountAmount),
    amountDue: formatMoney(order.amountDue),
    payments: [
      ...order.payments.map((payment) => ({
        label: payment.paymentMethodName,
        amount: formatMoney(payment.amount),
      })),
      ...(order.remainingDebt > 0
        ? [{ label: 'Còn nợ', amount: formatMoney(order.remainingDebt) }]
        : []),
    ],
  }
}

/** Nội dung gửi khách qua Zalo, tin nhắn. */
export function receiptText({
  title,
  contact,
  lines,
  totals,
  amountDue,
  payments,
}: Receipt): string {
  return [
    title,
    contact,
    '',
    ...lines.map((line) => `- ${line.label}: ${line.amount} (${line.note ?? ''})`),
    ...totals.map((row) => `${row.label}: ${row.amount}`),
    `KHÁCH PHẢI TRẢ: ${amountDue}`,
    ...payments.map((row) => `${row.label}: ${row.amount}`),
  ].join('\n')
}

function contactOf(...parts: readonly (string | null)[]): string {
  const [name, ...rest] = parts
  return [name?.trim() ? name : 'Khách lẻ', ...rest].filter((part) => part?.trim()).join(' · ')
}

function quantityNote(
  quantity: string,
  unit: string | null,
  discountedPrice: number | bigint,
): string {
  return `${formatDecimal(quantity)}${unit === null ? '' : ` ${unit}`} × ${formatMoney(discountedPrice)}`
}

/** Không giảm cả đơn thì tổng thành tiền trùng số phải trả, khỏi ghi hai lần. */
function discountRows(
  totalLineAmount: number | bigint,
  discount: number | bigint,
): readonly ReceiptRow[] {
  return discount > 0
    ? [
        { label: 'Tổng thành tiền', amount: formatMoney(totalLineAmount) },
        { label: 'Giảm giá cả đơn', amount: `−${formatMoney(discount)}` },
      ]
    : []
}
