import { httpClient } from '../../../../shared/api/httpClient'

/** Một danh mục ở M10, đúng `CategorySummary` của `/api/car-wash/categories`. */
export interface CategorySummary {
  readonly id: number
  /** Trống là danh mục cấp 1 (F39). */
  readonly parentId: number | null
  readonly name: string
  readonly sortOrder: number
  /** Trạng thái ẩn của riêng danh mục này; danh mục cha ẩn không đổi giá trị này (T33). */
  readonly isHidden: boolean
  /** Hàng hoá đang bán nằm trực tiếp trong danh mục, không gồm danh mục con. */
  readonly onSaleProductCount: number
}

export const categoriesQueryKey = ['car-wash', 'categories'] as const

const basePath = '/api/car-wash/categories'

function categoryPath(categoryId: number, action = ''): string {
  return `${basePath}/${String(categoryId)}${action}`
}

/** API danh mục (M10; F03, F04, F39). Chỉ chủ tiệm. */
export const categoriesApi = {
  list(signal?: AbortSignal): Promise<readonly CategorySummary[]> {
    return httpClient.get<readonly CategorySummary[]>(basePath, signal)
  },

  async create(name: string, parentId: number | null): Promise<number> {
    const created = await httpClient.post<{ id: number }>(basePath, { name, parentId })
    return created.id
  },

  async rename(categoryId: number, name: string): Promise<void> {
    await httpClient.put<undefined>(categoryPath(categoryId, '/name'), { name })
  },

  /** `parentId` trống: thành danh mục cấp 1. */
  async move(categoryId: number, parentId: number | null): Promise<void> {
    await httpClient.put<undefined>(categoryPath(categoryId, '/parent'), { parentId })
  },

  async hide(categoryId: number): Promise<void> {
    await httpClient.post<undefined>(categoryPath(categoryId, '/hide'), {})
  },

  async show(categoryId: number): Promise<void> {
    await httpClient.post<undefined>(categoryPath(categoryId, '/show'), {})
  },

  async moveUp(categoryId: number): Promise<void> {
    await httpClient.post<undefined>(categoryPath(categoryId, '/move-up'), {})
  },

  async moveDown(categoryId: number): Promise<void> {
    await httpClient.post<undefined>(categoryPath(categoryId, '/move-down'), {})
  },

  async remove(categoryId: number): Promise<void> {
    await httpClient.delete<undefined>(categoryPath(categoryId))
  },
}
