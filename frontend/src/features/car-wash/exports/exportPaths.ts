import { reportsPath } from '../reports/reportsPaths'
import { isKnownReport, type ExportTarget } from './exportsApi'

/** Bản in nằm dưới Báo cáo vì mọi báo cáo xuất được đều chỉ chủ tiệm (bảng 2.2). */
export const printPagePath = `${reportsPath}/print`

const reportParam = 'report'

/** Địa chỉ bản in của báo cáo, mang theo đủ bộ lọc để bản in khớp file Excel. */
export function printPathOf(target: ExportTarget): string {
  const params = new URLSearchParams(target.params)
  params.set(reportParam, target.report)
  return `${printPagePath}?${params.toString()}`
}

/** Đọc báo cáo cần in từ địa chỉ trang; báo cáo lạ thì trống. */
export function readPrintTarget(search: URLSearchParams): ExportTarget | null {
  const report = search.get(reportParam) ?? ''
  if (!isKnownReport(report)) {
    return null
  }
  const params = Object.fromEntries([...search].filter(([name]) => name !== reportParam))
  return { report, params }
}
