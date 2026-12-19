import { parseScaledDecimal } from '../../../calculations/money'
import type { SoldFigures, SortDirection } from './reportsApi'
import { reportParams } from './reportsPaths'

/** Cột sắp xếp đọc từ địa chỉ trang; sai thì dùng mặc định. */
export function readSort<TKey extends string>(
  params: URLSearchParams,
  keys: readonly TKey[],
  fallback: { key: TKey; direction: SortDirection },
): { key: TKey; direction: SortDirection } {
  const key = keys.find((candidate) => candidate === params.get(reportParams.sort))
  const direction = params.get(reportParams.direction)
  if (key === undefined || (direction !== 'ASC' && direction !== 'DESC')) {
    return fallback
  }
  return { key, direction }
}

export function writeSort(params: URLSearchParams, key: string, direction: SortDirection) {
  params.set(reportParams.sort, key)
  params.set(reportParams.direction, direction)
}

/** Cách sắp xếp trên điện thoại của M15, M16 (1.40). */
export const phoneSortOptions = [
  { key: 'netRevenue', direction: 'DESC', label: 'Doanh thu cao → thấp' },
  { key: 'netRevenue', direction: 'ASC', label: 'Doanh thu thấp → cao' },
  { key: 'quantity', direction: 'DESC', label: 'SL bán nhiều → ít' },
  { key: 'grossProfit', direction: 'DESC', label: 'Lợi nhuận cao → thấp' },
  { key: 'name', direction: 'ASC', label: 'Tên A → Z' },
] as const

export type FigureSortKey = 'quantity' | 'netRevenue' | 'costAmount' | 'grossProfit'

/** So hai dòng theo một cột số; số lượng so bằng số nguyên phần nghìn, không dùng số thực. */
export function compareFigures(a: SoldFigures, b: SoldFigures, key: FigureSortKey): number {
  if (key === 'quantity') {
    const difference =
      (parseScaledDecimal(a.quantity, 3) ?? 0n) - (parseScaledDecimal(b.quantity, 3) ?? 0n)
    return Math.sign(Number(difference))
  }
  return a[key] - b[key]
}

export function sortedBy<TRow extends SoldFigures>(
  rows: readonly TRow[],
  sort: { key: FigureSortKey | 'name'; direction: SortDirection },
  nameOf: (row: TRow) => string,
): TRow[] {
  const sign = sort.direction === 'ASC' ? 1 : -1
  return [...rows].sort((a, b) => {
    const order =
      sort.key === 'name'
        ? nameOf(a).localeCompare(nameOf(b), 'vi')
        : compareFigures(a, b, sort.key)
    return sign * order
  })
}
