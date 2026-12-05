import { describe, expect, it } from 'vitest'
import {
  decimalInputToApi,
  formatDecimal,
  formatMoney,
  groupThousands,
  moneyInputDigits,
} from './money'

describe('định dạng tiền và số (mục 8.5)', () => {
  it('tiền có dấu chấm ngăn nghìn và chữ đ', () => {
    expect(formatMoney(1_500_000)).toBe('1.500.000đ')
    expect(formatMoney(0)).toBe('0đ')
    expect(formatMoney(90_000n)).toBe('90.000đ')
    expect(formatMoney(-385_000)).toBe('−385.000đ')
  })

  it('ngăn nghìn cho chuỗi chữ số', () => {
    expect(groupThousands('999999999')).toBe('999.999.999')
    expect(groupThousands('500')).toBe('500')
  })

  it('số lẻ của máy chủ hiện bằng dấu phẩy', () => {
    expect(formatDecimal('185000.5')).toBe('185.000,5')
    expect(formatDecimal('33.33')).toBe('33,33')
    expect(formatDecimal('10')).toBe('10')
  })

  it('ô tiền chỉ giữ chữ số, bỏ số 0 đầu', () => {
    expect(moneyInputDigits('1.500.000')).toBe('1500000')
    expect(moneyInputDigits('00120')).toBe('120')
    expect(moneyInputDigits('0')).toBe('0')
    expect(moneyInputDigits('abc')).toBe('')
  })

  it('số gõ bằng dấu phẩy đổi sang dấu chấm cho API', () => {
    expect(decimalInputToApi('33,33')).toBe('33.33')
    expect(decimalInputToApi('185.000,5')).toBe('185000.5')
    expect(decimalInputToApi(' 10 ')).toBe('10')
    expect(decimalInputToApi('10.5')).toBe('10.5')
  })
})
