import { parseScaledDecimal, roundedDivision } from './money'

/** Ô số lượng theo bảng quy tắc ở mục 5.3. */

export const maxQuantityText = '9999.999'

export type QuantityParseResult = { ok: true; quantity: string } | { ok: false; message: string }

const maxQuantityScaled = 9_999_999n
const quantityDecimalPlaces = 3

/**
 * "5.5" và "5,5" đều là 5,5 (dấu chấm và phẩy đều là dấu thập phân); "1.000" là 1; "1.000,5" báo lỗi.
 * Trả về chuỗi số dấu chấm, bỏ số 0 thừa, như JSON của API.
 */
export function parseQuantity(typed: string): QuantityParseResult {
  const text = typed.trim().replace(',', '.')
  if (text.includes(',') || text.split('.').length > 2) {
    return { ok: false, message: 'Số lượng chỉ có một dấu thập phân' }
  }
  if (text.startsWith('-')) {
    return { ok: false, message: 'Số lượng phải lớn hơn 0' }
  }

  const scaled = parseScaledDecimal(text, quantityDecimalPlaces)
  if (scaled === null) {
    const isNumber = /^\d+(\.\d+)?$/.test(text)
    return { ok: false, message: isNumber ? 'Tối đa 3 chữ số sau dấu phẩy' : 'Nhập số lượng' }
  }
  if (scaled === 0n) {
    return { ok: false, message: 'Số lượng phải lớn hơn 0' }
  }
  if (scaled > maxQuantityScaled) {
    return { ok: false, message: 'Số lượng tối đa 9.999,999' }
  }
  return { ok: true, quantity: scaledToText(scaled) }
}

/** Số lượng có phần lẻ không (F07: hàng hoá tắt số lượng lẻ thì chỉ nhận số nguyên). */
export function isWholeQuantity(quantity: string): boolean {
  const scaled = parseScaledDecimal(quantity, quantityDecimalPlaces)
  return scaled !== null && scaled % 1_000n === 0n
}

/** Cộng hoặc trừ 1 đơn vị (nút −/+ ở M04, M05); null khi kết quả không lớn hơn 0 hoặc vượt tối đa. */
export function stepQuantity(quantity: string, step: 1 | -1): string | null {
  const scaled = parseScaledDecimal(quantity, quantityDecimalPlaces)
  if (scaled === null) {
    return null
  }
  const next = scaled + BigInt(step) * 1_000n
  if (next <= 0n || next > maxQuantityScaled) {
    return null
  }
  return scaledToText(next)
}

function scaledToText(scaled: bigint): string {
  const whole = scaled / 1_000n
  const fraction = (scaled % 1_000n).toString().padStart(3, '0').replace(/0+$/, '')
  return fraction === '' ? whole.toString() : `${whole.toString()}.${fraction}`
}

/** Số đếm ở kiểm kho, tồn ban đầu: như số lượng bán nhưng cho phép 0 (M24). */
export function parseCountedQuantity(typed: string): QuantityParseResult {
  const text = typed.trim().replace(',', '.')
  if (parseScaledDecimal(text, quantityDecimalPlaces) === 0n) {
    return { ok: true, quantity: '0' }
  }
  return parseQuantity(typed)
}

/** Chênh lệch số đếm − tồn sổ (M24); tồn sổ có thể âm. Trả về chuỗi có dấu như JSON của API. */
export function quantityDifference(counted: string, book: string): string {
  const difference = signedScaled(counted) - signedScaled(book)
  const sign = difference < 0n ? '-' : ''
  return sign + scaledToText(difference < 0n ? -difference : difference)
}

/** Thành tiền một dòng nhập hàng = làm tròn(số lượng × giá), như StockDocumentLine của máy chủ. */
export function purchaseLineAmount(quantity: string, unitPrice: number): bigint {
  return roundedDivision(signedScaled(quantity) * BigInt(unitPrice), 1_000n)
}

function signedScaled(quantity: string): bigint {
  const isNegative = quantity.startsWith('-')
  const scaled = parseScaledDecimal(
    isNegative ? quantity.slice(1) : quantity,
    quantityDecimalPlaces,
  )
  if (scaled === null) {
    throw new RangeError(`Số lượng không hợp lệ: ${quantity}`)
  }
  return isNegative ? -scaled : scaled
}
