import type { CategoryReport } from './reportsApi'
import type { FigureSortKey } from './reportSort'
import type { ReportContext } from './reportsPaths'

export type CategorySortKey = FigureSortKey | 'name'

export interface CategoryTableProps {
  report: CategoryReport
  context: ReportContext
  sort: { key: CategorySortKey; direction: 'ASC' | 'DESC' }
  onSort: (key: CategorySortKey, direction: 'ASC' | 'DESC') => void
}

/** Danh mục nào đang mở con; dùng chung cho bảng và danh sách. */
export interface OpenRows {
  openIds: ReadonlySet<number>
  onToggle: (categoryId: number) => void
  /** null khi không danh mục nào có con. */
  toggleAll: { label: string; isAllOpen: boolean; run: () => void } | null
}

export interface CategoryRowsViewProps extends CategoryTableProps {
  rows: OpenRows
}
