import { httpClient } from '../../../shared/api/httpClient'

/** Một hàng ở M23, đúng `StockItem`. Số lượng, giá vốn là số lẻ dạng chuỗi (K5). */
export interface StockItem {
  readonly productId: number
  readonly code: string
  readonly categoryId: number
  readonly name: string
  readonly unit: string | null
  readonly stockQuantity: string
  readonly costPrice: string
  /** Làm tròn(tồn × giá vốn), âm khi tồn âm. */
  readonly stockValue: number
}

/** Một trang M23. Tổng giá trị tồn của mọi hàng, không đổi theo bộ lọc. */
export interface StockListPage {
  readonly items: readonly StockItem[]
  readonly totalCount: number
  readonly page: number
  readonly pageSize: number
  readonly totalStockValue: number
}

/** Lọc ở M23: Tất cả, hoặc Hết hoặc âm. */
export type StockFilter = 'ALL' | 'OUT_OF_STOCK'

export interface StockListFilter {
  readonly search: string
  readonly categoryId: number | null
  readonly filter: StockFilter
}

export type StockMovementKind =
  'SALE' | 'SALE_CANCELLED' | 'PURCHASE' | 'PURCHASE_CANCELLED' | 'STOCKTAKE' | 'OPENING'

/** Một biến động kho (F44). Số lượng có dấu: cộng vào kho là dương. Bán, huỷ bán có hoá đơn; loại khác có phiếu kho. */
export interface StockMovement {
  readonly id: number
  readonly kind: StockMovementKind
  readonly quantity: string
  readonly unitCostPrice: string
  readonly stockQuantityAfter: string
  readonly costPriceAfter: string
  readonly orderId: number | null
  readonly invoiceCode: string | null
  readonly stockDocumentId: number | null
  readonly stockDocumentCode: string | null
  readonly createdAt: string
}

export interface StockMovementPage {
  readonly items: readonly StockMovement[]
  readonly totalCount: number
  readonly page: number
  readonly pageSize: number
}

export const inventoryQueryKey = ['car-wash', 'inventory'] as const

export function stockListQueryKey(filter: StockListFilter) {
  return [...inventoryQueryKey, 'stock', filter] as const
}

export function stockMovementsQueryKey(productId: number) {
  return [...inventoryQueryKey, 'movements', productId] as const
}

const stockPath = '/api/car-wash/stock'

/** API kho (F44–F46, M23, M24): chỉ chủ tiệm vì có giá vốn (bảng 2.2). */
export const inventoryApi = {
  listStock(filter: StockListFilter, page: number, signal?: AbortSignal): Promise<StockListPage> {
    // Chỉ gửi tham số khác mặc định (Tất cả, trang 1)
    const query = new URLSearchParams()
    if (filter.search.trim() !== '') {
      query.set('search', filter.search.trim())
    }
    if (filter.categoryId !== null) {
      query.set('categoryId', String(filter.categoryId))
    }
    if (filter.filter === 'OUT_OF_STOCK') {
      query.set('filter', filter.filter)
    }
    if (page > 1) {
      query.set('page', String(page))
    }
    const text = query.toString()
    return httpClient.get<StockListPage>(text === '' ? stockPath : `${stockPath}?${text}`, signal)
  },

  listMovements(productId: number, page: number, signal?: AbortSignal): Promise<StockMovementPage> {
    const path = `${stockPath}/${String(productId)}/movements`
    return httpClient.get<StockMovementPage>(
      page > 1 ? `${path}?page=${String(page)}` : path,
      signal,
    )
  },
}
