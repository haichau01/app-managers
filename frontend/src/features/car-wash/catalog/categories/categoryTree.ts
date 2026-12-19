import { toUnaccentedLowercase } from '../../../../shared/format/search'
import type { CategorySummary } from './categoriesApi'

/** Một dòng của danh sách M10: danh mục cấp 1, rồi các con ngay dưới. */
export interface CategoryRow {
  readonly category: CategorySummary
  readonly parent: CategorySummary | null
  /** Thứ tự trong nhóm cùng cha, đếm từ 1, và số danh mục của nhóm: để biết còn Lên trên, Xuống dưới được không (T32). */
  readonly position: number
  readonly groupSize: number
  readonly childCount: number
}

export type VisibilityStatus = 'VISIBLE' | 'HIDDEN' | 'HIDDEN_BY_PARENT'

// Cùng thứ tự với máy chủ: theo thứ tự rồi theo id
function bySortOrder(first: CategorySummary, second: CategorySummary): number {
  return first.sortOrder - second.sortOrder || first.id - second.id
}

/** Xếp danh sách phẳng của máy chủ thành cây 2 cấp (F39). */
export function toCategoryRows(categories: readonly CategorySummary[]): CategoryRow[] {
  const topLevel = categories.filter((category) => category.parentId === null).sort(bySortOrder)
  const childrenOf = (parentId: number) =>
    categories.filter((category) => category.parentId === parentId).sort(bySortOrder)

  return topLevel.flatMap((parent, parentIndex) => {
    const children = childrenOf(parent.id)
    const parentRow: CategoryRow = {
      category: parent,
      parent: null,
      position: parentIndex + 1,
      groupSize: topLevel.length,
      childCount: children.length,
    }
    const childRows = children.map((child, childIndex) => ({
      category: child,
      parent,
      position: childIndex + 1,
      groupSize: children.length,
      childCount: 0,
    }))
    return [parentRow, ...childRows]
  })
}

/** Tên trong ô chọn: con ghi kèm tên cha để phân biệt con trùng tên. */
export function categoryPathLabel({ category, parent }: CategoryRow): string {
  return parent === null ? category.name : `${parent.name} › ${category.name}`
}

/** Tìm theo tên, gõ không dấu cũng được. Giữ cả cây: cha khớp thì hiện các con, con khớp thì hiện kèm cha. */
export function searchCategoryRows(rows: readonly CategoryRow[], search: string): CategoryRow[] {
  const text = toUnaccentedLowercase(search)
  if (text === '') {
    return [...rows]
  }
  const matches = (category: CategorySummary) => toUnaccentedLowercase(category.name).includes(text)
  const matchedParentIds = new Set(
    rows.filter((row) => matches(row.category)).map((row) => row.parent?.id ?? row.category.id),
  )
  return rows.filter(
    (row) =>
      matchedParentIds.has(row.parent?.id ?? row.category.id) &&
      (row.parent === null || matches(row.category) || matches(row.parent)),
  )
}

/** Danh mục chọn được làm danh mục cha: chỉ danh mục cấp 1 (F39), trừ chính danh mục đang chuyển. */
export function parentChoices(
  categories: readonly CategorySummary[],
  exceptCategoryId?: number,
): CategorySummary[] {
  return categories
    .filter((category) => category.parentId === null && category.id !== exceptCategoryId)
    .sort(bySortOrder)
}

/** T33: con giữ trạng thái riêng, nhưng không hiện ở M03 khi cha ẩn. */
export function visibilityOf(row: CategoryRow): VisibilityStatus {
  if (row.category.isHidden) {
    return 'HIDDEN'
  }
  return row.parent?.isHidden ? 'HIDDEN_BY_PARENT' : 'VISIBLE'
}

export const visibilityLabels: Readonly<Record<VisibilityStatus, string>> = {
  VISIBLE: 'Đang hiện',
  HIDDEN: 'Đã ẩn',
  HIDDEN_BY_PARENT: 'Ẩn theo danh mục cha',
}
