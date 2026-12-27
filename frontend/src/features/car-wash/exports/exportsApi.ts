import { httpClient, type DownloadedFile } from '../../../shared/api/httpClient'

/** Kiểu cột như máy chủ gửi (ExportColumnTypes). */
export type ExportColumnType = 'TEXT' | 'MONEY' | 'NUMBER' | 'DATE_TIME'

export interface ExportColumn {
  readonly header: string
  readonly type: ExportColumnType
}

/** Tiền là số; số lẻ là chuỗi như "5.5"; thời điểm là chuỗi ISO; ô trống là null. */
export type ExportCell = string | number | null

export interface ExportTable {
  readonly columns: readonly ExportColumn[]
  readonly totalRow: readonly ExportCell[] | null
  readonly rows: readonly (readonly ExportCell[])[]
  readonly notes: readonly string[]
}

export interface ExportSection {
  readonly name: string
  readonly tables: readonly ExportTable[]
}

/** Báo cáo để in, cùng dữ liệu với file Excel (mục 10, thiết kế 1.26). */
export interface ExportDocument {
  readonly fileName: string
  readonly shopName: string | null
  readonly title: string
  readonly headerLines: readonly string[]
  readonly isLandscape: boolean
  readonly sections: readonly ExportSection[]
}

/** Phần của báo cáo quỹ ở M19, như máy chủ nhận (FundScopes). */
export const fundParts = [
  { value: 'CASH', label: 'Tiền mặt' },
  { value: 'BANK_ACCOUNTS', label: 'Tài khoản' },
  { value: 'TOTAL', label: 'Tổng hợp' },
] as const

export type FundPart = (typeof fundParts)[number]['value']

/**
 * Báo cáo cần xuất: đường dẫn con dưới /api/car-wash/exports/ và tham số lọc của màn trước (M19 không chọn lại).
 */
export interface ExportTarget {
  readonly report: string
  readonly params: Readonly<Record<string, string>>
}

// Chỉ các báo cáo này; bản in đọc `report` từ địa chỉ trang nên phải kiểm tra trước khi gọi API
const knownReports =
  /^(funds|expenses|report-categories|report-products|report-products\/\d+\/invoices|debts|stock)$/

export const fundsReport = 'funds'

export function isKnownReport(report: string): boolean {
  return knownReports.test(report)
}

function exportApiPath(target: ExportTarget, format: 'XLSX' | 'JSON'): string {
  const params = new URLSearchParams(target.params)
  params.set('format', format)
  return `/api/car-wash/exports/${target.report}?${params.toString()}`
}

export const exportsApi = {
  document(target: ExportTarget, signal?: AbortSignal): Promise<ExportDocument> {
    return httpClient.get<ExportDocument>(exportApiPath(target, 'JSON'), signal)
  },
  excel(target: ExportTarget): Promise<DownloadedFile> {
    return httpClient.getFile(exportApiPath(target, 'XLSX'))
  },
}
