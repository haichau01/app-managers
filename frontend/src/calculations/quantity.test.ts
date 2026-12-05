import { describe, expect, it } from 'vitest'
import { isWholeQuantity, parseQuantity, stepQuantity } from './quantity'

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
