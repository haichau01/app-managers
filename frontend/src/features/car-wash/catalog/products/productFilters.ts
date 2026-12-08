import type { CategorySummary } from '../categories/categoriesApi'
import type { ProductStatus, ProductSummary } from './productsApi'

/** Viết thường, bỏ dấu, "đ" thành "d", như `ten_khong_dau` của máy chủ (mục 9.3), để gõ "nhot" tìm được "Nhớt". */
export function toUnaccentedLowercase(text: string): string {
  return text.normalize('NFD').replace(/\p{M}/gu, '').replace(/[đĐ]/g, 'd').toLowerCase().trim()
}

export interface ProductFilter {
  readonly search: string
  /** Trống là mọi danh mục. Chọn danh mục cha thì gồm cả hàng hoá ở danh mục con (F39). */
  readonly categoryId: number | null
  readonly status: ProductStatus
}

/** Danh sách M11 sau khi tìm theo tên không dấu hoặc mã, lọc danh mục và trạng thái. */
export function filterProducts(
  products: readonly ProductSummary[],
  categories: readonly CategorySummary[],
  filter: ProductFilter,
): ProductSummary[] {
  const search = toUnaccentedLowercase(filter.search)
  const categoryIds = categoryWithChildren(categories, filter.categoryId)

  return products.filter(
    (product) =>
      product.status === filter.status &&
      (categoryIds === null || categoryIds.has(product.categoryId)) &&
      (search === '' ||
        product.unaccentedName.includes(search) ||
        product.code.toLowerCase().includes(search)),
  )
}

function categoryWithChildren(
  categories: readonly CategorySummary[],
  categoryId: number | null,
): ReadonlySet<number> | null {
  if (categoryId === null) {
    return null
  }
  const children = categories.filter((category) => category.parentId === categoryId)
  return new Set([categoryId, ...children.map((child) => child.id)])
}

/** 5.2: trùng tên trong cùng danh mục chỉ cảnh báo. So không phân biệt hoa thường, bỏ khoảng trắng hai đầu. */
export function hasSameNameInCategory(
  products: readonly ProductSummary[],
  candidate: { readonly name: string; readonly categoryId: number | null; readonly id?: number },
): boolean {
  const name = normalizeName(candidate.name)
  if (name === '' || candidate.categoryId === null) {
    return false
  }
  return products.some(
    (product) =>
      product.id !== candidate.id &&
      product.categoryId === candidate.categoryId &&
      normalizeName(product.name) === name,
  )
}

function normalizeName(name: string): string {
  return name.normalize('NFC').trim().toLocaleLowerCase('vi')
}

/** Danh mục trên đường dẫn `?category=`: M10 mở M11 lọc theo danh mục, Thêm mới tự điền danh mục đang mở. */
export const categorySearchParam = 'category'

/** Danh mục đọc từ đường dẫn; không có hoặc đã bị xoá thì là mọi danh mục. */
export function categoryIdParam(
  searchParams: URLSearchParams,
  categories: readonly CategorySummary[],
): number | null {
  const categoryId = Number(searchParams.get(categorySearchParam))
  return categories.some((category) => category.id === categoryId) ? categoryId : null
}
