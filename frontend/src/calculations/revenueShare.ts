import { roundedDivision } from './money'

/** Tỷ trọng doanh thu thuần của một dòng so với tổng, phần trăm nguyên (M15). Tổng 0đ thì không có tỷ trọng: 0. */
export function revenueSharePercent(part: bigint, total: bigint): number {
  return total <= 0n ? 0 : Number(roundedDivision(part * 100n, total))
}
