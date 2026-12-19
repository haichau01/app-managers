import type { CategoryReportRow } from './reportsApi'
import { productReportPath, wholeCategory, type ReportContext } from './reportsPaths'

/** M16 của cả danh mục cha, gồm mọi con. */
export function categoryLink(context: ReportContext, row: CategoryReportRow): string {
  return productReportPath({ ...context, ...wholeCategory(row.categoryId) })
}

/** M16 của danh mục con, chỉ phần bán khi còn thuộc cha này (mục 4.5). */
export function childCategoryLink(
  context: ReportContext,
  child: CategoryReportRow,
  parent: CategoryReportRow,
): string {
  return productReportPath({
    ...context,
    categoryId: child.categoryId,
    parentCategoryId: parent.categoryId,
  })
}
