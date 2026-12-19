import { describe, expect, it } from 'vitest'
import { revenueSharePercent } from './revenueShare'

describe('tỷ trọng doanh thu', () => {
  // Đơn mẫu 6.2: nhớt 1.414.286đ, rửa xe 85.714đ trên tổng 1.500.000đ
  it.each([
    [1_414_286n, 1_500_000n, 94],
    [85_714n, 1_500_000n, 6],
    [1n, 200n, 1],
    [0n, 1_500_000n, 0],
    [0n, 0n, 0],
  ])('%s trên %s là %s%%', (part, total, percent) => {
    expect(revenueSharePercent(part, total)).toBe(percent)
  })
})
