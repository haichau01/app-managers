import { periodSearch, type Period } from '../../../shared/period/period'
import type { CategoryFilter } from './reportsApi'

/** Đường dẫn các màn báo cáo; app khai cùng giá trị ở pages.ts cho menu. M15 là trang đầu. */
export const reportsPath = '/reports'

/**
 * Tham số trên địa chỉ trang. Kỳ, công tắc lợi nhuận và danh mục đi theo khi xuống, lên cấp (NT06; mục 3.3 giữ khoảng thời
 * gian).
 */
export const reportParams = {
  showProfit: 'profit',
  categoryId: 'category',
  parentCategoryId: 'parent',
  search: 'q',
  sort: 'sort',
  direction: 'dir',
} as const

/** Danh mục đi qua ở M15; trống là "Tất cả". Danh mục cha chỉ có khi mở dòng danh mục con. */
export interface ReportContext extends CategoryFilter {
  readonly period: Period
  readonly showsProfit: boolean
}

/** Chọn cả danh mục, hoặc "Tất cả" khi trống. */
export function wholeCategory(categoryId: number | null): CategoryFilter {
  return { categoryId, parentCategoryId: null }
}

/** Tham số danh mục gửi API và file xuất. */
export function categoryQuery(filter: CategoryFilter): Record<string, string> {
  const query: Record<string, string> = {}
  if (filter.categoryId === null) {
    return query
  }
  query.categoryId = String(filter.categoryId)
  if (filter.parentCategoryId !== null) {
    query.parentCategoryId = String(filter.parentCategoryId)
  }
  return query
}

function contextSearch(context: ReportContext): string {
  const params = new URLSearchParams(periodSearch(context.period))
  if (context.showsProfit) {
    params.set(reportParams.showProfit, '1')
  }
  if (context.categoryId !== null) {
    params.set(reportParams.categoryId, String(context.categoryId))
  }
  if (context.categoryId !== null && context.parentCategoryId !== null) {
    params.set(reportParams.parentCategoryId, String(context.parentCategoryId))
  }
  return params.toString()
}

/** M15 */
export function categoryReportPath(context: ReportContext): string {
  return `${reportsPath}?${contextSearch({ ...context, ...wholeCategory(null) })}`
}

/** M27 */
export function expenseReportPath(context: ReportContext): string {
  return `${reportsPath}/expenses?${contextSearch({ ...context, ...wholeCategory(null) })}`
}

/** M16; danh mục trống là mở trực tiếp ("Tất cả"). */
export function productReportPath(context: ReportContext): string {
  return `${reportsPath}/products?${contextSearch(context)}`
}

/** M17 */
export function productInvoicesPath(context: ReportContext, productId: number): string {
  return `${reportsPath}/products/${String(productId)}?${contextSearch(context)}`
}

/** Đọc danh mục, công tắc lợi nhuận từ địa chỉ trang. */
export function readReportOptions(params: URLSearchParams) {
  const categoryId = readId(params, reportParams.categoryId)
  return {
    showsProfit: params.get(reportParams.showProfit) === '1',
    categoryId,
    parentCategoryId: categoryId === null ? null : readId(params, reportParams.parentCategoryId),
  }
}

function readId(params: URLSearchParams, name: string): number | null {
  const id = Number(params.get(name))
  return Number.isSafeInteger(id) && id > 0 ? id : null
}
