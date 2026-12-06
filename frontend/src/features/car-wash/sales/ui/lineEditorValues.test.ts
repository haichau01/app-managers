import { describe, expect, it } from 'vitest'
import { newLineOf } from '../domain/draftOrder'
import { carWash } from '../salesTestData'
import { validateLine, valuesOf, type LineEditorValues } from './lineEditorValues'

const line = newLineOf(carWash, 'line-1')

function errorsFor(change: Partial<LineEditorValues>) {
  const result = validateLine(line, { ...valuesOf(line), ...change })
  return 'errors' in result ? result.errors : {}
}

// M05: câu lỗi giảm giá theo ô người bán vừa gõ
describe('validateLine', () => {
  it.each(['150', '33,333', 'abc'])('giảm %s%% thì báo khoảng phần trăm', (text) => {
    expect(errorsFor({ discountMode: 'PERCENT', discountText: text }).discount).toBe(
      'Giảm từ 0 đến 100%, tối đa 2 chữ số sau dấu phẩy',
    )
  })

  it('giảm tiền lớn hơn đơn giá thì báo số tiền giảm', () => {
    expect(errorsFor({ discountMode: 'AMOUNT', discountText: '60000' }).discount).toBe(
      'Số tiền giảm không được lớn hơn đơn giá',
    )
  })

  it('giá mới cao hơn đơn giá thì gợi ý Công việc phát sinh', () => {
    expect(errorsFor({ lastEdited: 'newPrice', newPriceDigits: '60000' }).discount).toMatch(
      /Công việc phát sinh/,
    )
  })

  it('giảm 10% hợp lệ', () => {
    const result = validateLine(line, {
      ...valuesOf(line),
      discountMode: 'PERCENT',
      discountText: '10',
    })

    expect('line' in result && result.line.discount).toEqual({ type: 'PERCENT', percent: '10' })
  })
})
