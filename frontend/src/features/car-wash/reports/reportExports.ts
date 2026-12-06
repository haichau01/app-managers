import { periodLabel } from '../../../shared/period/period'
import type { ReportContext } from './reportsPaths'

/** Tham số chung khi xuất M15–M17: thời gian và cột lợi nhuận như đang xem (F33). */
export function reportExportParams(context: ReportContext): Record<string, string> {
  const params: Record<string, string> = { from: context.period.from, to: context.period.to }
  if (context.showsProfit) {
    params.profit = 'true'
  }
  return params
}

/** Dòng bộ lọc hiện ở M19 cho báo cáo doanh thu. */
export function reportFilterLines(context: ReportContext, filters: readonly string[]): string[] {
  const lines = [periodLabel(context.period), ...filters]
  if (context.showsProfit) {
    lines.push('Có giá vốn và lợi nhuận gộp')
  }
  return lines
}
