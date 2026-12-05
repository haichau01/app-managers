import { describe, expect, it } from 'vitest'
import examples from './moneyExamples.json'
import { parseScaledDecimal, roundedDivision } from './money'

describe('roundedDivision', () => {
  // Cùng bộ ví dụ với MoneyRoundingTests của máy chủ (mục 16.2)
  it.each(examples.rounding)('$name', ({ amount, expected }) => {
    const fractionDigits = amount.split('.')[1]?.length ?? 0
    const scaled = parseScaledDecimal(amount, fractionDigits)

    expect(scaled).not.toBeNull()
    expect(roundedDivision(scaled ?? 0n, 10n ** BigInt(fractionDigits))).toBe(BigInt(expected))
  })

  it('làm tròn số âm ra xa số 0 như máy chủ', () => {
    expect(roundedDivision(-25n, 10n)).toBe(-3n)
  })
})

describe('parseScaledDecimal', () => {
  it('đổi chuỗi số lẻ thành số nguyên đã nhân', () => {
    expect(parseScaledDecimal('33.33', 2)).toBe(3333n)
    expect(parseScaledDecimal('10', 2)).toBe(1000n)
    expect(parseScaledDecimal('10.50', 2)).toBe(1050n)
  })

  it('bỏ số 0 thừa ở cuối trước khi đếm số lẻ', () => {
    expect(parseScaledDecimal('33.330', 2)).toBe(3333n)
  })

  it('từ chối chuỗi không phải số hoặc quá nhiều số lẻ', () => {
    expect(parseScaledDecimal('33.333', 2)).toBeNull()
    expect(parseScaledDecimal('-1', 2)).toBeNull()
    expect(parseScaledDecimal('1,5', 2)).toBeNull()
    expect(parseScaledDecimal('', 2)).toBeNull()
  })
})
