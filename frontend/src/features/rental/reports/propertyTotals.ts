import type { PropertyReport } from '../rentalApi'

/** Tổng các khu là cộng đúng các dòng đang hiện (PNT07). */
export function totalOf(
  reports: readonly PropertyReport[],
  pick: (report: PropertyReport) => number,
): number {
  return reports.reduce((total, report) => total + pick(report), 0)
}
