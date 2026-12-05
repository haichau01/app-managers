/**
 * Nơi duy nhất React tính tiền (mục 16.2, mục 8 thiết kế source base). Chỉ để xem trước; máy chủ luôn tính lại.
 * Tính bằng BigInt trên số nguyên, không nhân số thập phân của JavaScript (0,1 + 0,2 ≠ 0,3).
 */

const decimalTextPattern = /^(\d+)(?:\.(\d+))?$/

/**
 * Đổi chuỗi số không âm như "33.33" thành số nguyên đã nhân 10^decimalPlaces: "33.33" với 2 số lẻ thành 3333n.
 * Trả về null nếu không phải số hoặc có nhiều số lẻ hơn decimalPlaces.
 */
export function parseScaledDecimal(text: string, decimalPlaces: number): bigint | null {
  const match = decimalTextPattern.exec(text)
  if (match === null) {
    return null
  }

  const [, wholePart = '', fractionPart = ''] = match
  const significantFraction = fractionPart.replace(/0+$/, '')
  if (significantFraction.length > decimalPlaces) {
    return null
  }

  return BigInt(wholePart + significantFraction.padEnd(decimalPlaces, '0'))
}

/** numerator ÷ denominator làm tròn đến 1 đồng, từ 0,5 trở lên thì làm tròn lên như MoneyRounding của máy chủ (mục 6.1). */
export function roundedDivision(numerator: bigint, denominator: bigint): bigint {
  if (denominator <= 0n) {
    throw new RangeError('Số chia phải dương.')
  }

  const isNegative = numerator < 0n
  const magnitude = isNegative ? -numerator : numerator
  const rounded = (magnitude * 2n + denominator) / (denominator * 2n)
  return isNegative ? -rounded : rounded
}
