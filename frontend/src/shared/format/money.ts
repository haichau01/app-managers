/** Định dạng số theo mục 8.5: dấu chấm ngăn nghìn, dấu phẩy thập phân. */

const thousandsGroups = /\B(?=(\d{3})+(?!\d))/g

/** "1500000" thành "1.500.000"; chỉ nhận chuỗi chữ số. */
export function groupThousands(digits: string): string {
  return digits.replace(thousandsGroups, '.')
}

/** Tiền: 1.500.000đ; tiền âm có dấu trừ (−385.000đ). */
export function formatMoney(amount: number | bigint): string {
  const isNegative = amount < 0
  const digits = String(isNegative ? -amount : amount)
  return `${isNegative ? '−' : ''}${groupThousands(digits)}đ`
}

/** Số lẻ JSON của máy chủ ("185000.5", "33.33") thành chữ người Việt đọc: "185.000,5", "33,33". */
export function formatDecimal(text: string): string {
  const [wholePart = '', fractionPart] = text.split('.')
  const grouped = groupThousands(wholePart)
  return fractionPart ? `${grouped},${fractionPart}` : grouped
}

/** Ô nhập tiền: chỉ giữ chữ số người dùng gõ, bỏ dấu chấm và chữ khác. */
export function moneyInputDigits(text: string): string {
  return text.replace(/\D/g, '').replace(/^0+(?=\d)/, '')
}

// Dấu chấm chỉ đứng trước từng nhóm 3 chữ số; một dấu phẩy thập phân (mục 8.5)
const numberInputPattern = /^(\d{1,3}(\.\d{3})+|\d+)(,\d+)?$/

/**
 * Số gõ có đúng cách viết mục 8.5 không. "185.5" bị từ chối: không đoán là 185,5 hay 1.855,
 * vì đoán sai thì giá vốn lệch nghìn lần mà không ai biết.
 */
export function isWellFormedNumberInput(text: string): boolean {
  return numberInputPattern.test(text.trim())
}

/** Số người dùng gõ ("185.000,5") thành dạng của API ("185000.5"): bỏ dấu chấm ngăn nghìn, dấu phẩy thành dấu chấm. */
export function decimalInputToApi(text: string): string {
  return text.trim().replace(/\./g, '').replace(',', '.')
}
