import { describe, expect, it } from 'vitest'
import {
  isWholeQuantity,
  parseCountedQuantity,
  parseQuantity,
  purchaseLineAmount,
  quantityDifference,
  stepQuantity,
} from './quantity'

describe('parseQuantity', () => {
  // Bảng quy tắc ô số lượng, mục 5.3; NT02
  it.each([
    ['5.5', '5.5'],
    ['5,5', '5.5'],
    ['1.000', '1'],
    [' 2 ', '2'],
    ['9999.999', '9999.999'],
  ])('"%s" hiểu là %s', (typed, quantity) => {
    expect(parseQuantity(typed)).toEqual({ ok: true, quantity })
  })

  it.each([
    ['1.000,5', 'Số lượng chỉ có một dấu thập phân'],
    ['0', 'Số lượng phải lớn hơn 0'],
    ['-1', 'Số lượng phải lớn hơn 0'],
    ['0,1234', 'Tối đa 3 chữ số sau dấu phẩy'],
    ['10000', 'Số lượng tối đa 9.999,999'],
    ['abc', 'Nhập số lượng'],
  ])('"%s" báo "%s"', (typed, message) => {
    expect(parseQuantity(typed)).toEqual({ ok: false, message })
  })
})

describe('stepQuantity', () => {
  it('bấm − ở 5,5 thành 4,5', () => {
    expect(stepQuantity('5.5', -1)).toBe('4.5')
  })

  it('không cho xuống tới 0', () => {
    expect(stepQuantity('1', -1)).toBeNull()
    expect(stepQuantity('0.5', -1)).toBeNull()
  })

  it('bấm + ở 1 thành 2', () => {
    expect(stepQuantity('1', 1)).toBe('2')
  })
})

describe('isWholeQuantity', () => {
  it('phân biệt số nguyên và số lẻ', () => {
    expect(isWholeQuantity('2')).toBe(true)
    expect(isWholeQuantity('1.5')).toBe(false)
  })
})

// M24: kiểm kho, tồn ban đầu
describe('parseCountedQuantity', () => {
  it('số đếm 0 hợp lệ', () => {
    expect(parseCountedQuantity('0')).toEqual({ ok: true, quantity: '0' })
    expect(parseCountedQuantity('0,0')).toEqual({ ok: true, quantity: '0' })
  })

  it('số khác theo quy tắc số lượng', () => {
    expect(parseCountedQuantity('24,5')).toEqual({ ok: true, quantity: '24.5' })
    expect(parseCountedQuantity('-1').ok).toBe(false)
    expect(parseCountedQuantity('').ok).toBe(false)
  })
})

describe('quantityDifference', () => {
  it('số đếm trừ tồn sổ, kể cả tồn sổ âm', () => {
    expect(quantityDifference('18', '20')).toBe('-2')
    expect(quantityDifference('5', '-2')).toBe('7')
    expect(quantityDifference('20.5', '20.5')).toBe('0')
  })
})

describe('purchaseLineAmount', () => {
  it('số lượng × giá, nửa đồng làm tròn lên như máy chủ', () => {
    expect(purchaseLineAmount('10', 110_000)).toBe(1_100_000n)
    expect(purchaseLineAmount('1.5', 333)).toBe(500n)
  })
})
