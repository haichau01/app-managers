import { httpClient } from '../../../shared/api/httpClient'
import { setPageParams, type PageRequest } from '../../../shared/usePagedList'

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
  listStock(
    filter: StockListFilter,
    request: PageRequest,
    signal?: AbortSignal,
  ): Promise<StockListPage> {
    // Chỉ gửi tham số khác mặc định (Tất cả, trang 1, 50 dòng)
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
    setPageParams(query, request)
    const text = query.toString()
    return httpClient.get<StockListPage>(text === '' ? stockPath : `${stockPath}?${text}`, signal)
  },

  listMovements(
    productId: number,
    request: PageRequest,
    signal?: AbortSignal,
  ): Promise<StockMovementPage> {
    const path = `${stockPath}/${String(productId)}/movements`
    const query = new URLSearchParams()
    setPageParams(query, request)
    const text = query.toString()
    return httpClient.get<StockMovementPage>(text === '' ? path : `${path}?${text}`, signal)
  },
}

export type StockDocumentKind = 'PURCHASE' | 'STOCKTAKE' | 'OPENING'

/** Một dòng M24. Kiểm kho, tồn ban đầu: `quantity` là số đếm, `bookQuantity` là tồn sổ app đang thấy. */
export interface StockDocumentLineRequest {
  readonly productId: number
  readonly quantity: string
  /** Kiểm kho không có giá. */
  readonly unitPrice: number | null
  /** Chỉ kiểm kho, tồn ban đầu. */
  readonly bookQuantity: string | null
}

/** Form M24. Nhà cung cấp, "Trả tiền từ quỹ" chỉ có ở phiếu nhập. */
export interface StockDocumentRequest {
  readonly idempotencyKey: string
  readonly kind: StockDocumentKind
  readonly supplierName: string | null
  readonly note: string | null
  readonly fundId: number | null
  readonly lines: readonly StockDocumentLineRequest[]
}

export interface StockDocumentCreated {
  readonly id: number
  readonly code: string
}

export interface StockDocumentLine {
  readonly productId: number
  readonly productCode: string
  readonly productName: string
  readonly unit: string | null
  readonly quantity: string
  readonly bookQuantity: string | null
  readonly unitPrice: number
  readonly lineAmount: number
}

/** Chi tiết phiếu kho, đúng `StockDocumentDetail`. Chỉ phiếu nhập còn hiệu lực mới huỷ được. */
export interface StockDocumentDetail {
  readonly id: number
  readonly code: string
  readonly kind: StockDocumentKind
  readonly supplierName: string | null
  readonly note: string | null
  readonly totalAmount: number
  readonly fundId: number | null
  readonly fundName: string | null
  readonly fundEntryId: number | null
  readonly fundEntryCode: string | null
  readonly createdByName: string
  readonly createdAt: string
  readonly status: 'ACTIVE' | 'CANCELLED'
  readonly cancelReason: string | null
  readonly cancelledByName: string | null
  readonly cancelledAt: string | null
  readonly lines: readonly StockDocumentLine[]
}

export function stockDocumentQueryKey(stockDocumentId: number) {
  return [...inventoryQueryKey, 'documents', stockDocumentId] as const
}

const stockDocumentsPath = '/api/car-wash/stock-documents'

/** Phiếu kho (F45, F46, M24): chỉ chủ tiệm. */
export const stockDocumentsApi = {
  get(stockDocumentId: number, signal?: AbortSignal): Promise<StockDocumentDetail> {
    return httpClient.get<StockDocumentDetail>(
      `${stockDocumentsPath}/${String(stockDocumentId)}`,
      signal,
    )
  },

  create(request: StockDocumentRequest): Promise<StockDocumentCreated> {
    return httpClient.post<StockDocumentCreated>(stockDocumentsPath, request)
  },

  async cancel(stockDocumentId: number, reason: string): Promise<void> {
    await httpClient.post<undefined>(`${stockDocumentsPath}/${String(stockDocumentId)}/cancel`, {
      reason,
    })
  },
}
