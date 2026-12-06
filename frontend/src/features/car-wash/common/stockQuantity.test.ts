import { describe, expect, it } from 'vitest'
import { formatStockQuantity, isOutOfStock } from './stockQuantity'

describe('số tồn', () => {
  it.each([
    ['24.5', false],
    ['0.001', false],
    ['0', true],
    ['0.000', true],
    ['-2', true],
  ])('tồn %s: hết hàng là %s', (stockQuantity, expected) => {
    expect(isOutOfStock(stockQuantity)).toBe(expected)
  })

  it('ghi số lẻ kiểu Việt Nam kèm đơn vị, tồn âm có dấu trừ', () => {
    expect(formatStockQuantity('1234.5', 'lít')).toBe('1.234,5 lít')
    expect(formatStockQuantity('-2', 'chai')).toBe('−2 chai')
    expect(formatStockQuantity('3', null)).toBe('3')
  })
})
