import { httpClient } from '../../../../shared/api/httpClient'

export type DiscountType = 'AMOUNT' | 'PERCENT'
export type ProductStatus = 'ON_SALE' | 'DISCONTINUED'

/** Một hàng hoá ở M11, đúng `ProductSummary` của `/api/car-wash/products`. Có giá vốn nên chỉ chủ tiệm nhận. */
export interface ProductSummary {
  readonly id: number
  readonly code: string
  readonly categoryId: number
  readonly name: string
  /** Viết thường, bỏ dấu; máy chủ tính theo tên, dùng để tìm. */
  readonly unaccentedName: string
  readonly salePrice: number
  /** Trống là không giảm. */
  readonly discountType: DiscountType | null
  readonly discountAmount: number | null
  /** Phần trăm dạng chuỗi, ví dụ "33.33". */
  readonly discountPercent: string | null
  /** Máy chủ tính (mục 6.1 quy tắc 1). */
  readonly discountedPrice: number
  readonly unit: string | null
  readonly allowsFractionalQuantity: boolean
  readonly requiresPriceAtSale: boolean
  /** Giá vốn một đơn vị, dạng chuỗi. */
  readonly costPrice: string
  /** Đang theo dõi tồn kho: giá vốn tự tính, không sửa tay (mục 6.6). */
  readonly isStockTracked: boolean
  /** Tồn kho dạng chuỗi; 0 khi không theo dõi. */
  readonly stockQuantity: string
  readonly status: ProductStatus
  /** Đã có trong đơn hoặc phiếu kho: chỉ ngừng bán hoặc xoá mềm, không xoá hẳn (F06). */
  readonly hasSales: boolean
}

/** Các ô của form M11 gửi lên; trạng thái chỉ gửi khi thêm. */
export interface ProductRequest {
  readonly categoryId: number
  readonly name: string
  readonly salePrice: number
  readonly discountType: DiscountType | null
  readonly discountAmount: number | null
  readonly discountPercent: string | null
  readonly unit: string | null
  readonly allowsFractionalQuantity: boolean
  readonly requiresPriceAtSale: boolean
  readonly costPrice: string
}

export interface CreatedProduct {
  readonly id: number
  readonly code: string
}

export const productsQueryKey = ['car-wash', 'products'] as const

export function productQueryKey(productId: number) {
  return [...productsQueryKey, productId] as const
}

const basePath = '/api/car-wash/products'

function productPath(productId: number, action = ''): string {
  return `${basePath}/${String(productId)}${action}`
}

/** API hàng hoá (M11; F05–F08). Chỉ chủ tiệm. */
export const productsApi = {
  list(signal?: AbortSignal): Promise<readonly ProductSummary[]> {
    return httpClient.get<readonly ProductSummary[]>(basePath, signal)
  },

  get(productId: number, signal?: AbortSignal): Promise<ProductSummary> {
    return httpClient.get<ProductSummary>(productPath(productId), signal)
  },

  create(request: ProductRequest, status: ProductStatus): Promise<CreatedProduct> {
    return httpClient.post<CreatedProduct>(basePath, { ...request, status })
  },

  async update(productId: number, request: ProductRequest): Promise<void> {
    await httpClient.put<undefined>(productPath(productId), request)
  },

  /** Ẩn hàng đã có lịch sử, giữ hoá đơn và báo cáo cũ (F06). Chỉ cấp cao nhất và quản trị. */
  async softDelete(productId: number): Promise<void> {
    await httpClient.post<undefined>(productPath(productId, '/soft-delete'), {})
  },

  async discontinue(productId: number): Promise<void> {
    await httpClient.post<undefined>(productPath(productId, '/discontinue'), {})
  },

  async resume(productId: number): Promise<void> {
    await httpClient.post<undefined>(productPath(productId, '/resume'), {})
  },

  async startStockTracking(productId: number): Promise<void> {
    await httpClient.post<undefined>(productPath(productId, '/start-stock-tracking'), {})
  },

  /** Chỉ tắt được khi tồn bằng 0 (STOCK_NOT_EMPTY). */
  async stopStockTracking(productId: number): Promise<void> {
    await httpClient.post<undefined>(productPath(productId, '/stop-stock-tracking'), {})
  },

  async remove(productId: number): Promise<void> {
    await httpClient.delete<undefined>(productPath(productId))
  },
}
