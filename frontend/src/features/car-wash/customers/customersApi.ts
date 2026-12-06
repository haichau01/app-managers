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

/** Một trang danh sách khách, đúng `CustomerListPage`. Tổng nợ chỉ chủ tiệm nhận. */
interface CustomerListPage {
  readonly items: readonly CustomerSummary[]
  readonly totalCount: number
  readonly page: number
  readonly pageSize: number
  readonly totalDebt: number | null
}

export interface CustomerRequest {
  readonly name: string
  readonly phone: string | null
  readonly licensePlate: string | null
}

export type CustomerAction = 'allow-debt' | 'disallow-debt' | 'deactivate' | 'activate'

export const customersQueryKey = ['car-wash', 'customers'] as const

export function customerListQueryKey(search: string) {
  return [...customersQueryKey, 'list', search] as const
}

export function customerQueryKey(customerId: number) {
  return [...customersQueryKey, 'detail', customerId] as const
}

const customersPath = '/api/car-wash/customers'

/** API khách hàng (F40): cả hai vai trò tìm, thêm, sửa; cho phép nợ và ngừng dùng chỉ chủ tiệm (bảng 2.2). */
export const customersApi = {
  // shortcut: chỉ trang đầu 50 khách; bước 10 thêm Xem thêm, lọc Đang nợ và tổng nợ ở M21
  async list(search: string, signal?: AbortSignal): Promise<readonly CustomerSummary[]> {
    const query =
      search.trim() === '' ? '' : `?${new URLSearchParams({ search: search.trim() }).toString()}`
    const page = await httpClient.get<CustomerListPage>(`${customersPath}${query}`, signal)
    return page.items
  },

  get(customerId: number, signal?: AbortSignal): Promise<CustomerSummary> {
    return httpClient.get<CustomerSummary>(`${customersPath}/${String(customerId)}`, signal)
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
}
