import { describe, expect, it } from 'vitest'
import { firstMonthRent } from './firstMonthRent'

describe('tiền phòng tháng đầu (mục 17.5, 17.6)', () => {
  it('ví dụ 2: vào 10/12, ở 22 ngày của tháng 31 ngày', () => {
    expect(firstMonthRent(2_500_000n, '2026-12-10', '2027-12-09')).toEqual({
      lastDate: '2026-12-31',
      days: 22,
      amount: 1_774_194n,
    })
  })

  it('vào ngày 1 thì đúng giá thuê cả tháng', () => {
    expect(firstMonthRent(2_500_000n, '2027-02-01', null)).toEqual({
      lastDate: '2027-02-28',
      days: 28,
      amount: 2_500_000n,
    })
  })

  it('hết hạn ngay trong tháng đầu thì chỉ tính đến ngày hết hạn', () => {
    expect(firstMonthRent(3_100_000n, '2026-12-10', '2026-12-19').days).toBe(10)
    expect(firstMonthRent(3_100_000n, '2026-12-10', '2026-12-19').amount).toBe(1_000_000n)
  })
})
