import { periodSearch, type Period } from '../../../shared/period/period'

/** Đường dẫn các màn báo cáo; app khai cùng giá trị ở pages.ts cho menu. M15 là trang đầu. */
export const reportsPath = '/reports'

/**
 * Tham số trên địa chỉ trang. Kỳ, công tắc lợi nhuận và thư mục đi theo khi xuống, lên cấp (NT06; mục 3.3 giữ khoảng thời
 * gian).
 */
export const reportParams = {
  showProfit: 'profit',
  categoryId: 'category',
  search: 'q',
  sort: 'sort',
  direction: 'dir',
} as const

export interface ReportContext {
  readonly period: Period
  readonly showsProfit: boolean
  /** Thư mục đi qua ở M15; trống là "Tất cả". */
  readonly categoryId: number | null
}

function contextSearch(context: ReportContext): string {
  const params = new URLSearchParams(periodSearch(context.period))
  if (context.showsProfit) {
    params.set(reportParams.showProfit, '1')
  }
  if (context.categoryId !== null) {
    params.set(reportParams.categoryId, String(context.categoryId))
  }
  return params.toString()
}

/** M15 */
export function categoryReportPath(context: ReportContext): string {
  return `${reportsPath}?${contextSearch({ ...context, categoryId: null })}`
}

/** M16; thư mục trống là mở trực tiếp ("Tất cả"). */
export function productReportPath(context: ReportContext): string {
  return `${reportsPath}/products?${contextSearch(context)}`
}

/** M17 */
export function productInvoicesPath(context: ReportContext, productId: number): string {
  return `${reportsPath}/products/${String(productId)}?${contextSearch(context)}`
}

/** Đọc thư mục, công tắc lợi nhuận từ địa chỉ trang. */
export function readReportOptions(params: URLSearchParams) {
  const categoryId = Number(params.get(reportParams.categoryId))
  return {
    showsProfit: params.get(reportParams.showProfit) === '1',
    categoryId: Number.isSafeInteger(categoryId) && categoryId > 0 ? categoryId : null,
  }
}
