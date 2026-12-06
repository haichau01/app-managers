import { setPageParams, type PageRequest } from '../../../shared/usePagedList'
import { httpClient } from '../../../shared/api/httpClient'

/** Một khách ở M21, đúng `CustomerSummary`. */
export interface CustomerSummary {
  readonly id: number
  readonly name: string
  readonly phone: string | null
  readonly licensePlate: string | null
  readonly canOweDebt: boolean
  readonly isActive: boolean
  readonly remainingDebt: number
  readonly oldestDebtAt: string | null
}

/** Một trang danh sách khách, đúng `CustomerListPage`. Tổng nợ mọi khách chỉ chủ tiệm nhận. */
export interface CustomerListPage {
  readonly items: readonly CustomerSummary[]
  readonly totalCount: number
  readonly page: number
  readonly pageSize: number
  readonly totalDebt: number | null
}

/** Lọc ở M21. */
export type CustomerFilter = 'ALL' | 'OWING'

export interface CustomerListFilter {
  readonly search: string
  readonly filter: CustomerFilter
}

/** Một hoá đơn còn nợ: phải trả, ghi nợ lúc bán, còn nợ. Thu ngân không nhận phải trả, ghi nợ của hoá đơn ngày trước (bảng 2.2). */
export interface OwedInvoice {
  readonly orderId: number
  readonly invoiceCode: string
  readonly completedAt: string
  readonly amountDue: number | null
  readonly debtAmount: number | null
  readonly remaining: number
}

/** Một phiếu thu nợ trong lịch sử, kể cả phiếu đã huỷ. */
export interface DebtReceiptSummary {
  readonly id: number
  readonly code: string
  readonly occurredAt: string
  readonly amount: number
  readonly paymentMethodName: string
  readonly status: 'ACTIVE' | 'CANCELLED'
  readonly cancelReason: string | null
  readonly createdByName: string
}

/** Chi tiết khách ở M21: hoá đơn còn nợ cũ nhất trước, lịch sử thu nợ mới nhất trước. */
export interface CustomerDetail extends CustomerSummary {
  readonly owedInvoices: readonly OwedInvoice[]
  readonly debtReceipts: readonly DebtReceiptSummary[]
}

export interface CustomerRequest {
  readonly name: string
  readonly phone: string | null
  readonly licensePlate: string | null
}

export type CustomerAction = 'allow-debt' | 'disallow-debt' | 'deactivate' | 'activate'

/** Khách khác có cùng số điện thoại (M21: cảnh báo, không chặn). */
export interface PhoneMatch {
  readonly id: number
  readonly name: string
}

export type AllocationMode = 'OLDEST_FIRST' | 'SINGLE_INVOICE'

/** Form M22. `received`: tiền mặt khách đưa hoặc số tiền chuyển. */
export interface DebtCollectionRequest {
  readonly idempotencyKey: string
  readonly customerId: number
  readonly paymentMethodId: number
  readonly fundId: number | null
  readonly received: number
  readonly allocationMode: AllocationMode
  readonly orderId: number | null
}

export interface DebtReceiptCreated {
  readonly id: number
  readonly code: string
  readonly amount: number
  readonly changeAmount: number
}

export const customersQueryKey = ['car-wash', 'customers'] as const

export function customerListQueryKey(filter: CustomerListFilter) {
  return [...customersQueryKey, 'list', filter] as const
}

export function customerQueryKey(customerId: number) {
  return [...customersQueryKey, 'detail', customerId] as const
}

export function phoneMatchesQueryKey(phone: string, exceptCustomerId: number | null) {
  return [...customersQueryKey, 'phone-matches', phone, exceptCustomerId] as const
}

const customersPath = '/api/car-wash/customers'
const debtReceiptsPath = '/api/car-wash/debt-receipts'

/**
 * API khách hàng và thu nợ (F40–F43): cả hai vai trò tìm, thêm, sửa, thu nợ; cho phép nợ, ngừng dùng, huỷ phiếu thu nợ
 * chỉ chủ tiệm (bảng 2.2).
 */
export const customersApi = {
  list(
    filter: CustomerListFilter,
    request: PageRequest,
    signal?: AbortSignal,
  ): Promise<CustomerListPage> {
    // Chỉ gửi tham số khác mặc định (Tất cả, trang 1, 50 dòng)
    const query = new URLSearchParams()
    if (filter.search.trim() !== '') {
      query.set('search', filter.search.trim())
    }
    if (filter.filter === 'OWING') {
      query.set('filter', filter.filter)
    }
    setPageParams(query, request)
    const text = query.toString()
    return httpClient.get<CustomerListPage>(
      text === '' ? customersPath : `${customersPath}?${text}`,
      signal,
    )
  },

  get(customerId: number, signal?: AbortSignal): Promise<CustomerDetail> {
    return httpClient.get<CustomerDetail>(`${customersPath}/${String(customerId)}`, signal)
  },

  phoneMatches(
    phone: string,
    exceptCustomerId: number | null,
    signal?: AbortSignal,
  ): Promise<readonly PhoneMatch[]> {
    const query = new URLSearchParams({ phone })
    if (exceptCustomerId !== null) {
      query.set('exceptCustomerId', String(exceptCustomerId))
    }
    return httpClient.get<readonly PhoneMatch[]>(
      `${customersPath}/phone-matches?${query.toString()}`,
      signal,
    )
  },

  async create(request: CustomerRequest): Promise<number> {
    const created = await httpClient.post<{ id: number }>(customersPath, request)
    return created.id
  },

  async update(customerId: number, request: CustomerRequest): Promise<void> {
    await httpClient.put<undefined>(`${customersPath}/${String(customerId)}`, request)
  },

  async act(customerId: number, action: CustomerAction): Promise<void> {
    await httpClient.post<undefined>(`${customersPath}/${String(customerId)}/${action}`, {})
  },

  collectDebt(request: DebtCollectionRequest): Promise<DebtReceiptCreated> {
    return httpClient.post<DebtReceiptCreated>(debtReceiptsPath, request)
  },

  async cancelDebtReceipt(debtReceiptId: number, reason: string): Promise<void> {
    await httpClient.post<undefined>(`${debtReceiptsPath}/${String(debtReceiptId)}/cancel`, {
      reason,
    })
  },
}
