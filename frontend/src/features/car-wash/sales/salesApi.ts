import { httpClient } from '../../../shared/api/httpClient'
import { setPageParams, type PageRequest } from '../../../shared/usePagedList'

export type DiscountType = 'AMOUNT' | 'PERCENT'
export type LineDiscountType = 'AMOUNT' | 'PERCENT' | 'NEW_PRICE'
export type OrderStatus = 'DRAFT' | 'COMPLETED' | 'CANCELLED'
export type PaymentMethodKind = 'CASH' | 'BANK_TRANSFER'
export type OrderListTab = 'INVOICES' | 'DRAFTS' | 'CANCELLED'

/** Danh mục đang hiện ở M03, đúng `SalesCategory`. */
export interface SalesCategory {
  readonly id: number
  readonly parentId: number | null
  readonly name: string
  readonly sortOrder: number
}

/** Hàng hoá đang bán ở M03, đúng `SalesProduct`. Không có giá vốn (NT20). */
export interface SalesProduct {
  readonly id: number
  readonly code: string
  readonly categoryId: number
  readonly name: string
  readonly unaccentedName: string
  readonly salePrice: number
  readonly discountType: DiscountType | null
  readonly discountAmount: number | null
  readonly discountPercent: string | null
  readonly discountedPrice: number
  readonly unit: string | null
  readonly allowsFractionalQuantity: boolean
  readonly requiresPriceAtSale: boolean
  /** Tồn kho dạng chuỗi; trống là hàng không theo dõi kho. */
  readonly stockQuantity: string | null
}

export interface SalesCatalog {
  readonly categories: readonly SalesCategory[]
  readonly products: readonly SalesProduct[]
}

export interface PaymentOption {
  readonly id: number
  readonly name: string
  readonly kind: PaymentMethodKind
  readonly defaultFundId: number | null
}

export interface ReceivingAccount {
  readonly id: number
  readonly name: string
  readonly isDefault: boolean
}

/** Hình thức và tài khoản đang dùng cho M06; không có số dư (mục 2.2). */
export interface PaymentOptions {
  readonly paymentMethods: readonly PaymentOption[]
  readonly accounts: readonly ReceivingAccount[]
}

export interface OrderLineDetail {
  readonly id: number
  readonly productId: number
  readonly productCode: string
  readonly productName: string
  readonly unit: string | null
  readonly categoryName: string
  /** Chuỗi số lẻ dấu chấm, ví dụ "5.5". */
  readonly quantity: string
  readonly unitPrice: number
  readonly discountType: LineDiscountType | null
  readonly discountAmount: number | null
  readonly discountPercent: string | null
  readonly discountedPrice: number
  readonly listAmount: number
  readonly lineAmount: number
  readonly allocatedOrderDiscount: number
  readonly netRevenue: number
  readonly note: string | null
  readonly allowsFractionalQuantity: boolean
  readonly requiresPriceAtSale: boolean
}

export interface PaymentDetail {
  readonly id: number
  readonly paymentMethodName: string
  readonly fundId: number
  readonly fundName: string
  readonly amount: number
}

export interface DebtCollectionDetail {
  readonly fundId: number
  readonly fundName: string
  readonly amount: number
}

/** Một đơn ở M04 mở lại, M07, M09; đúng `OrderDetail`. Không có giá vốn. */
export interface OrderDetail {
  readonly id: number
  readonly orderCode: string
  readonly invoiceCode: string | null
  readonly clientOrderId: string
  readonly status: OrderStatus
  readonly version: number
  readonly licensePlate: string | null
  readonly customerName: string | null
  readonly customerPhone: string | null
  readonly totalListAmount: number
  readonly totalLineAmount: number
  readonly orderDiscountType: DiscountType | null
  readonly orderDiscountPercent: string | null
  readonly orderDiscountAmount: number
  readonly amountDue: number
  readonly cashReceived: number
  readonly changeAmount: number
  /** Khách ghi nợ (F41); trống nếu thu đủ. */
  readonly customerId: number | null
  /** Phần ghi nợ lúc hoàn tất (9.3, ghi_no). */
  readonly debtAmount: number
  readonly createdAt: string
  readonly createdByName: string
  readonly completedAt: string | null
  readonly collectedById: number | null
  readonly collectedByName: string | null
  readonly cancelledAt: string | null
  readonly cancelledByName: string | null
  readonly cancelReason: string | null
  readonly recreatedFromOrderId: number | null
  readonly lines: readonly OrderLineDetail[]
  readonly payments: readonly PaymentDetail[]
  /** Tiền thu nợ còn hiệu lực đã trừ vào hoá đơn, theo quỹ đã nhận; huỷ hoá đơn hoàn cả phần này (6.5 quy tắc 5). */
  readonly debtCollections: readonly DebtCollectionDetail[]
  /** Số còn nợ của hoá đơn (6.5 quy tắc 1); 0 với đơn chưa hoàn tất hay đã huỷ. */
  readonly remainingDebt: number
}

/** Nội dung đơn gửi khi Lưu tạm và khi thanh toán (`OrderInput`). */
export interface OrderRequest {
  readonly clientOrderId: string
  readonly version: number | null
  readonly licensePlate: string | null
  readonly customerName: string | null
  readonly customerPhone: string | null
  readonly orderDiscountType: DiscountType | null
  readonly orderDiscountAmount: number | null
  readonly orderDiscountPercent: string | null
  readonly lines: readonly OrderLineRequest[]
}

export interface OrderLineRequest {
  readonly lineId: number | null
  readonly productId: number
  readonly quantity: string
  readonly unitPrice: number
  readonly discountType: LineDiscountType | null
  readonly discountAmount: number | null
  readonly discountPercent: string | null
  readonly newPrice: number | null
  readonly note: string | null
}

export interface PaymentRequest {
  readonly paymentMethodId: number
  readonly fundId: number | null
  /** Khoản tiền mặt: tiền khách đưa. */
  readonly amount: number
}

export interface CheckoutRequest {
  readonly order: OrderRequest
  readonly paymentAttemptId: string
  readonly expectedAmountDue: number
  readonly payments: readonly PaymentRequest[]
  /** Có khi bật Ghi nợ phần còn thiếu (F41, M06). */
  readonly debtCustomerId?: number
}

export interface OrderListItem {
  readonly id: number
  readonly orderCode: string
  readonly invoiceCode: string | null
  readonly status: OrderStatus
  readonly licensePlate: string | null
  readonly customerName: string | null
  readonly amountDue: number
  readonly createdAt: string
  readonly completedAt: string | null
  readonly cancelledAt: string | null
  readonly cancelReason: string | null
  readonly paymentMethodNames: readonly string[]
  /** Số còn nợ của hoá đơn (6.5 quy tắc 1); 0 là không nợ. */
  readonly remainingDebt: number
}

export interface OrderListSummary {
  readonly count: number
  readonly amount: number
  readonly paymentMethodAmount: number | null
  readonly isFiltered: boolean
  /** Tab Hoá đơn: tổng còn nợ của các hoá đơn theo bộ lọc ("Trong đó còn nợ"). */
  readonly remainingDebtAmount: number
}

export interface OrderListPage {
  readonly items: readonly OrderListItem[]
  readonly summary: OrderListSummary
  readonly page: number
  readonly pageSize: number
}

export interface OrderListFilter {
  readonly tab: OrderListTab
  /** Ngày dạng 2026-12-01 theo giờ Việt Nam. */
  readonly from: string
  readonly to: string
  readonly search: string
  readonly paymentMethodId: number | null
  /** Lọc "Còn nợ" của tab Hoá đơn. */
  readonly isOwingOnly: boolean
}

/** Phiếu quỹ của đơn ở M09, chỉ chủ tiệm. */
export interface OrderFundEntry {
  readonly id: number
  readonly code: string
  readonly kind: 'SALE' | 'REFUND'
  readonly direction: 'IN' | 'OUT'
  readonly fundName: string
  readonly amount: number
  readonly occurredAt: string
  readonly status: 'ACTIVE' | 'CANCELLED'
}

/** Hoá đơn trong Thùng rác (F54). */
export interface DeletedInvoice {
  readonly id: number
  readonly invoiceCode: string
  readonly licensePlate: string | null
  readonly customerName: string | null
  readonly amountDue: number
  readonly completedAt: string
  readonly deletedAt: string
  readonly deletedByName: string
  readonly restorableUntil: string
}

export const salesCatalogQueryKey = ['car-wash', 'sales', 'catalog'] as const
export const paymentOptionsQueryKey = ['car-wash', 'sales', 'payment-options'] as const
export const ordersQueryKey = ['car-wash', 'orders'] as const

export const invoiceTrashQueryKey = [...ordersQueryKey, 'trash'] as const

export function orderQueryKey(orderId: number) {
  return [...ordersQueryKey, 'detail', orderId] as const
}

export function orderListQueryKey(filter: OrderListFilter) {
  return [...ordersQueryKey, 'list', filter] as const
}

export function orderFundEntriesQueryKey(orderId: number) {
  return [...ordersQueryKey, 'fund-entries', orderId] as const
}

const ordersPath = '/api/car-wash/orders'

function orderPath(orderId: number, action = ''): string {
  return `${ordersPath}/${String(orderId)}${action}`
}

/** API bán hàng (M03–M09; F09–F24). Cả hai vai trò, trừ huỷ hoá đơn và phiếu quỹ của đơn. */
export const salesApi = {
  catalog(signal?: AbortSignal): Promise<SalesCatalog> {
    return httpClient.get<SalesCatalog>('/api/car-wash/sales/catalog', signal)
  },

  paymentOptions(signal?: AbortSignal): Promise<PaymentOptions> {
    return httpClient.get<PaymentOptions>('/api/car-wash/sales/payment-options', signal)
  },

  saveDraft(request: OrderRequest): Promise<OrderDetail> {
    return httpClient.post<OrderDetail>(`${ordersPath}/drafts`, request)
  },

  checkout(request: CheckoutRequest): Promise<OrderDetail> {
    return httpClient.post<OrderDetail>(`${ordersPath}/checkout`, request)
  },

  get(orderId: number, signal?: AbortSignal): Promise<OrderDetail> {
    return httpClient.get<OrderDetail>(orderPath(orderId), signal)
  },

  list(
    filter: OrderListFilter,
    request: PageRequest,
    signal?: AbortSignal,
  ): Promise<OrderListPage> {
    const query = new URLSearchParams({
      tab: filter.tab,
      from: filter.from,
      to: filter.to,
    })
    setPageParams(query, request)
    if (filter.search.trim() !== '') {
      query.set('search', filter.search.trim())
    }
    if (filter.paymentMethodId !== null) {
      query.set('paymentMethodId', String(filter.paymentMethodId))
    }
    if (filter.isOwingOnly) {
      query.set('filter', 'OWING')
    }
    return httpClient.get<OrderListPage>(`${ordersPath}?${query.toString()}`, signal)
  },

  fundEntries(orderId: number, signal?: AbortSignal): Promise<readonly OrderFundEntry[]> {
    return httpClient.get<readonly OrderFundEntry[]>(orderPath(orderId, '/fund-entries'), signal)
  },

  async cancelDraft(orderId: number, reason: string): Promise<void> {
    await httpClient.post<undefined>(orderPath(orderId, '/cancel-draft'), { reason })
  },

  async cancelInvoice(orderId: number, reason: string): Promise<void> {
    await httpClient.post<undefined>(orderPath(orderId, '/cancel-invoice'), { reason })
  },

  /** Chuyển hoá đơn cùng phiếu quỹ, công nợ, kho vào Thùng rác (F54). Chỉ cấp cao nhất và quản trị. */
  async deleteInvoice(orderId: number, confirmedCode: string): Promise<void> {
    await httpClient.delete<undefined>(
      `${orderPath(orderId)}?confirmedCode=${encodeURIComponent(confirmedCode)}`,
    )
  },

  listTrash(signal?: AbortSignal): Promise<readonly DeletedInvoice[]> {
    return httpClient.get<readonly DeletedInvoice[]>(`${ordersPath}/trash`, signal)
  },

  async restoreInvoice(orderId: number): Promise<void> {
    await httpClient.post<undefined>(orderPath(orderId, '/restore'), {})
  },

  cancelAndRecreate(orderId: number, reason: string): Promise<OrderDetail> {
    return httpClient.post<OrderDetail>(orderPath(orderId, '/cancel-and-recreate'), { reason })
  },
}
