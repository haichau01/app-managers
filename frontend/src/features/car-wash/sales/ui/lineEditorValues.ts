import { lineDiscountedPrice, priceOrder } from '../../../../calculations/orderPricing'
import { isWholeQuantity, parseQuantity } from '../../../../calculations/quantity'
import { formatDecimal } from '../../../../shared/format/money'
import { toLineDiscount, type DraftLineDiscount, type DraftOrderLine } from '../domain/draftOrder'

export const maxNoteLength = 200

/** Ô giảm giá đang nhập theo đồng hay phần trăm; gõ ở ô Giá mới thì giá mới là chuẩn (6.1 quy tắc 1). */
export type DiscountMode = 'AMOUNT' | 'PERCENT'

/** Giá trị các ô của M05 như người dùng gõ. Tiền chỉ giữ chữ số; phần trăm, số lượng là chữ gõ. */
export interface LineEditorValues {
  readonly quantityText: string
  readonly unitPriceDigits: string
  readonly discountMode: DiscountMode
  readonly discountText: string
  readonly newPriceDigits: string
  /** Người dùng vừa gõ ô nào trong hai ô giảm giá và giá mới. */
  readonly lastEdited: 'discount' | 'newPrice'
  readonly note: string
}

export interface LineEditorErrors {
  quantity?: string
  unitPrice?: string
  discount?: string
  note?: string
}

export function valuesOf(line: DraftOrderLine): LineEditorValues {
  const discount = line.discount
  return {
    quantityText: formatDecimal(line.quantity),
    unitPriceDigits: String(line.unitPrice),
    discountMode: discount?.type === 'PERCENT' ? 'PERCENT' : 'AMOUNT',
    discountText: discountTextOf(discount),
    newPriceDigits: discount?.type === 'NEW_PRICE' ? String(discount.newPrice) : '',
    lastEdited: discount?.type === 'NEW_PRICE' ? 'newPrice' : 'discount',
    note: line.note,
  }
}

/** Giảm giá theo ô người dùng gõ sau cùng; trống hoặc 0 là không giảm (T38). */
export function discountOf(values: LineEditorValues, unitPrice: number): DraftLineDiscount | null {
  if (values.lastEdited === 'newPrice') {
    if (values.newPriceDigits === '') {
      return null
    }
    const newPrice = Number(values.newPriceDigits)
    return newPrice === unitPrice ? null : { type: 'NEW_PRICE', newPrice }
  }
  const text = values.discountText.trim()
  if (text === '') {
    return null
  }
  if (values.discountMode === 'AMOUNT') {
    const amount = Number(text.replace(/\D/g, ''))
    return amount === 0 ? null : { type: 'AMOUNT', amount }
  }
  const percent = text.replace(',', '.')
  return Number(percent) === 0 ? null : { type: 'PERCENT', percent }
}

/** Kiểm tra theo M05 và mục 5.3; trả về dòng mới hoặc lỗi từng ô. */
export function validateLine(
  line: DraftOrderLine,
  values: LineEditorValues,
): { line: DraftOrderLine } | { errors: LineEditorErrors } {
  const errors: LineEditorErrors = {}
  const quantity = parseQuantity(values.quantityText)
  if (!quantity.ok) {
    errors.quantity = quantity.message
  } else if (!line.allowsFractionalQuantity && !isWholeQuantity(quantity.quantity)) {
    errors.quantity = 'Hàng hoá này chỉ bán số lượng nguyên'
  }

  const unitPrice = unitPriceOf(line, values)
  if (line.requiresPriceAtSale && unitPrice <= 0) {
    errors.unitPrice = 'Nhập đơn giá lớn hơn 0'
  }

  const discount = discountOf(values, unitPrice)
  if (lineDiscountedPrice(BigInt(unitPrice), toLineDiscount(discount)) === null) {
    errors.discount = discountErrorOf(discount)
  }

  if (values.note.trim().length > maxNoteLength) {
    errors.note = `Tối đa ${String(maxNoteLength)} ký tự`
  }

  if (Object.keys(errors).length > 0 || !quantity.ok) {
    return { errors }
  }
  return {
    line: { ...line, quantity: quantity.quantity, unitPrice, discount, note: values.note.trim() },
  }
}

/** Giá mới và thành tiền xem trước khi đang gõ; null khi các ô chưa đúng. */
export function previewOf(
  line: DraftOrderLine,
  values: LineEditorValues,
): { discountedPrice: bigint; lineAmount: bigint } | null {
  const unitPrice = unitPriceOf(line, values)
  const quantity = parseQuantity(values.quantityText)
  if (!quantity.ok) {
    return null
  }
  const result = priceOrder(
    [
      {
        quantity: quantity.quantity,
        unitPrice: BigInt(unitPrice),
        discount: toLineDiscount(discountOf(values, unitPrice)),
      },
    ],
    null,
  )
  const priced = result.ok ? result.price.lines[0] : undefined
  return priced === undefined
    ? null
    : { discountedPrice: priced.discountedPrice, lineAmount: priced.lineAmount }
}

// Hàng hoá nhập giá khi bán lấy đơn giá người bán gõ; hàng hoá khác giữ đơn giá của dòng (6.1 quy tắc 11)
function unitPriceOf(line: DraftOrderLine, values: LineEditorValues): number {
  return line.requiresPriceAtSale ? Number(values.unitPriceDigits || '0') : line.unitPrice
}

// Câu lỗi theo ô người bán vừa gõ (M05): phần trăm, số tiền giảm hay giá mới
function discountErrorOf(discount: DraftLineDiscount | null): string {
  switch (discount?.type) {
    case 'PERCENT':
      return 'Giảm từ 0 đến 100%, tối đa 2 chữ số sau dấu phẩy'
    case 'AMOUNT':
      return 'Số tiền giảm không được lớn hơn đơn giá'
    default:
      return 'Giá mới không được cao hơn đơn giá. Cần thu thêm, hãy chọn Công việc phát sinh'
  }
}

function discountTextOf(discount: DraftLineDiscount | null): string {
  if (discount?.type === 'AMOUNT') {
    return String(discount.amount)
  }
  if (discount?.type === 'PERCENT') {
    return formatDecimal(discount.percent)
  }
  return ''
}
