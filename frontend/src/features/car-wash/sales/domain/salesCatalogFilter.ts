import { toUnaccentedLowercase } from '../../catalog/products/productFilters'
import type { SalesCatalog, SalesCategory, SalesProduct } from '../salesApi'

/** Lựa chọn ở M03: danh mục cha đang mở (trống là Tất cả) và danh mục con (trống là Tất cả của danh mục cha). */
export interface CategorySelection {
  readonly parentId: number | null
  readonly childId: number | null
}

export function sortedCategories(categories: readonly SalesCategory[]): SalesCategory[] {
  return [...categories].sort((a, b) => a.sortOrder - b.sortOrder || a.id - b.id)
}

export function parentCategories(catalog: SalesCatalog): SalesCategory[] {
  return sortedCategories(catalog.categories.filter((category) => category.parentId === null))
}

/** Hàng nút danh mục con chỉ hiện khi danh mục đang chọn có con (M03). */
export function childCategories(catalog: SalesCatalog, parentId: number | null): SalesCategory[] {
  if (parentId === null) {
    return []
  }
  return sortedCategories(catalog.categories.filter((category) => category.parentId === parentId))
}

/**
 * Hàng hoá hiện ở M03. Đang tìm thì tìm trong mọi danh mục theo tên không dấu hoặc mã, không phân biệt hoa thường (F10);
 * không tìm thì theo danh mục đang chọn, danh mục cha gồm cả các con (F39).
 */
export function visibleProducts(
  catalog: SalesCatalog,
  selection: CategorySelection,
  search: string,
): SalesProduct[] {
  const text = toUnaccentedLowercase(search)
  if (text !== '') {
    return catalog.products.filter(
      (product) =>
        product.unaccentedName.includes(text) || product.code.toLowerCase().includes(text),
    )
  }
  if (selection.parentId === null) {
    return [...catalog.products]
  }
  const categoryIds =
    selection.childId === null
      ? new Set([
          selection.parentId,
          ...childCategories(catalog, selection.parentId).map((child) => child.id),
        ])
      : new Set([selection.childId])
  return catalog.products.filter((product) => categoryIds.has(product.categoryId))
}
