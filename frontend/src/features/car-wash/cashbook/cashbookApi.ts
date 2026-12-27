import { httpClient } from '../../../shared/api/httpClient'
import { setPageParams, type PageRequest } from '../../../shared/usePagedList'

export type FundKind = 'CASH' | 'BANK_ACCOUNT'
export type PaymentMethodKind = 'CASH' | 'BANK_TRANSFER'

/** Một quỹ ở M13, đúng `FundSummary`. Số dư theo kỳ ở `CashbookBalances`. */
export interface FundSummary {
  readonly id: number
  readonly name: string
  readonly kind: FundKind
  readonly bankName: string | null
  readonly accountNumber: string | null
  readonly isDefault: boolean
  readonly isActive: boolean
  /** Đồng, cho phép âm (M13). */
  readonly openingBalance: number
  /** Ngày bắt đầu dạng 2026-12-01; phiếu không ghi trước ngày này. */
  readonly startDate: string
}

/** Đầu kỳ, tổng thu, tổng chi, cuối kỳ (6.1 quy tắc 9). */
export interface BalanceSummary {
  readonly opening: number
  readonly totalIn: number
  readonly totalOut: number
  readonly closing: number
  /** Kỳ có ngày bắt đầu của một quỹ: M12 ghi chú dưới đầu kỳ (quy tắc 16). */
  readonly hasStartDateInPeriod: boolean
}

export interface FundBalanceSummary {
  readonly fund: FundSummary
  readonly balance: BalanceSummary
}

/** Số dư theo kỳ cho ba tab M12 và từng quỹ M13. */
export interface CashbookBalances {
  readonly from: string
  readonly to: string
  readonly cash: BalanceSummary
  readonly bankAccounts: BalanceSummary
  readonly total: BalanceSummary
  readonly funds: readonly FundBalanceSummary[]
}

/** Tab M12, như API nhận. */
export type FundScope = 'CASH' | 'BANK_ACCOUNTS' | 'TOTAL'

export type FundEntryKind =
  | 'SALE'
  | 'DEBT_COLLECTION'
  | 'REFUND'
  | 'STOCK_PURCHASE'
  | 'OTHER_IN'
  | 'OTHER_OUT'
  | 'FUND_TRANSFER'

/** Loại phiếu tạo tay ở M14. */
export type ManualFundEntryKind = Extract<FundEntryKind, 'OTHER_IN' | 'OTHER_OUT' | 'FUND_TRANSFER'>

export type FundDirection = 'IN' | 'OUT'
export type DocumentStatus = 'ACTIVE' | 'CANCELLED'

export interface FundEntryListFilter {
  readonly scope: FundScope
  /** Ngày dạng 2026-12-01 theo giờ Việt Nam. */
  readonly from: string
  readonly to: string
  readonly fundId: number | null
  readonly kind: FundEntryKind | null
}

/** Một giao dịch ở M12. Chuyển quỹ nằm trọn trong tab thì hiện xám, không tính thu chi. */
export interface FundEntryListItem {
  readonly id: number
  readonly code: string
  readonly kind: FundEntryKind
  readonly direction: FundDirection
  readonly fundId: number
  readonly fundName: string
  readonly counterpartFundName: string | null
  readonly amount: number
  readonly occurredAt: string
  readonly description: string
  readonly orderId: number | null
  readonly invoiceCode: string | null
  readonly createdByName: string
  readonly status: DocumentStatus
  readonly isInternalTransfer: boolean
}

export interface FundEntryListPage {
  readonly items: readonly FundEntryListItem[]
  readonly totalCount: number
  readonly page: number
  readonly pageSize: number
}

/** Chi tiết phiếu. `isManual`: phiếu tạo tay, có nút Huỷ phiếu (M14). */
export interface FundEntryDetail {
  readonly id: number
  readonly code: string
  readonly kind: FundEntryKind
  readonly direction: FundDirection
  readonly fundId: number
  readonly fundName: string
  readonly counterpartFundId: number | null
  readonly counterpartFundName: string | null
  readonly amount: number
  readonly occurredAt: string
  readonly description: string
  readonly orderId: number | null
  readonly invoiceCode: string | null
  readonly createdByName: string
  readonly createdAt: string
  readonly status: DocumentStatus
  readonly cancelReason: string | null
  readonly cancelledByName: string | null
  readonly cancelledAt: string | null
  readonly isManual: boolean
  /** Chỉ có ở phiếu chi tay; trống là chưa phân loại (F52). */
  readonly expenseTypeName: string | null
}

/** Form M14. Thiếu `occurredAt` thì máy chủ lấy giờ của nó; có là ghi lùi ngày. */
export interface FundEntryRequest {
  readonly idempotencyKey: string
  readonly kind: ManualFundEntryKind
  readonly amount: number
  readonly fundId: number
  readonly toFundId: number | null
  /** Chỉ có khi chi (F52). */
  readonly expenseTypeId: number | null
  readonly description: string | null
  readonly occurredAt: string | null
}

export interface FundEntryCreated {
  readonly id: number
  readonly code: string
}

export interface BankAccountRequest {
  readonly name: string
  readonly bankName: string | null
  readonly accountNumber: string | null
}

/** Một hình thức ở M20, đúng `PaymentMethodSummary`. Tài khoản trống là tài khoản mặc định lúc thu (9.3). */
export interface PaymentMethodSummary {
  readonly id: number
  readonly name: string
  readonly kind: PaymentMethodKind
  readonly defaultFundId: number | null
  readonly sortOrder: number
  readonly isActive: boolean
  /** Đã dùng để thu tiền thì không đổi loại (M20). */
  readonly hasPayments: boolean
}

export interface PaymentMethodRequest {
  readonly name: string
  readonly kind: PaymentMethodKind
  readonly defaultFundId: number | null
}

/** Loại chi ở M14, M20 (F52). */
export interface ExpenseTypeSummary {
  readonly id: number
  readonly name: string
  readonly isActive: boolean
}

export const expenseTypesQueryKey = ['car-wash', 'expense-types'] as const
export const fundsQueryKey = ['car-wash', 'funds'] as const
export const paymentMethodsQueryKey = ['car-wash', 'payment-methods'] as const
export const fundEntriesQueryKey = ['car-wash', 'fund-entries'] as const

// Nằm dưới khoá quỹ, để sửa quỹ thì tải lại cả số dư
export function balancesQueryKey(from: string, to: string) {
  return [...fundsQueryKey, 'balances', from, to] as const
}

export function fundEntryListQueryKey(filter: FundEntryListFilter) {
  return [...fundEntriesQueryKey, 'list', filter] as const
}

export function fundEntryQueryKey(fundEntryId: number) {
  return [...fundEntriesQueryKey, 'detail', fundEntryId] as const
}

const fundsPath = '/api/car-wash/funds'
const paymentMethodsPath = '/api/car-wash/payment-methods'
const expenseTypesPath = '/api/car-wash/expense-types'
const fundEntriesPath = '/api/car-wash/fund-entries'

/** API quỹ, sổ quỹ và hình thức thanh toán, chỉ chủ tiệm (bảng 2.2). */
export const cashbookApi = {
  funds(signal?: AbortSignal): Promise<readonly FundSummary[]> {
    return httpClient.get<readonly FundSummary[]>(fundsPath, signal)
  },

  balances(from: string, to: string, signal?: AbortSignal): Promise<CashbookBalances> {
    const query = new URLSearchParams({ from, to })
    return httpClient.get<CashbookBalances>(`${fundsPath}/balances?${query.toString()}`, signal)
  },

  async setOpening(fundId: number, openingBalance: number, startDate: string): Promise<void> {
    await httpClient.put<undefined>(`${fundsPath}/${String(fundId)}/opening`, {
      openingBalance,
      startDate,
    })
  },

  fundEntries(
    filter: FundEntryListFilter,
    request: PageRequest,
    signal?: AbortSignal,
  ): Promise<FundEntryListPage> {
    const query = new URLSearchParams({
      scope: filter.scope,
      from: filter.from,
      to: filter.to,
    })
    setPageParams(query, request)
    if (filter.fundId !== null) {
      query.set('fundId', String(filter.fundId))
    }
    if (filter.kind !== null) {
      query.set('kind', filter.kind)
    }
    return httpClient.get<FundEntryListPage>(`${fundEntriesPath}?${query.toString()}`, signal)
  },

  fundEntry(fundEntryId: number, signal?: AbortSignal): Promise<FundEntryDetail> {
    return httpClient.get<FundEntryDetail>(`${fundEntriesPath}/${String(fundEntryId)}`, signal)
  },

  createFundEntry(request: FundEntryRequest): Promise<FundEntryCreated> {
    return httpClient.post<FundEntryCreated>(fundEntriesPath, request)
  },

  async cancelFundEntry(fundEntryId: number, reason: string): Promise<void> {
    await httpClient.post<undefined>(`${fundEntriesPath}/${String(fundEntryId)}/cancel`, {
      reason,
    })
  },

  async createBankAccount(request: BankAccountRequest, isDefault: boolean): Promise<void> {
    await httpClient.post<{ id: number }>(fundsPath, { ...request, isDefault })
  },

  async updateBankAccount(fundId: number, request: BankAccountRequest): Promise<void> {
    await httpClient.put<undefined>(`${fundsPath}/${String(fundId)}`, request)
  },

  async fundAction(
    fundId: number,
    action: 'set-default' | 'deactivate' | 'activate',
  ): Promise<void> {
    await httpClient.post<undefined>(`${fundsPath}/${String(fundId)}/${action}`, {})
  },

  expenseTypes(signal?: AbortSignal): Promise<readonly ExpenseTypeSummary[]> {
    return httpClient.get<readonly ExpenseTypeSummary[]>(expenseTypesPath, signal)
  },

  createExpenseType(name: string): Promise<{ id: number }> {
    return httpClient.post<{ id: number }>(expenseTypesPath, { name })
  },

  async renameExpenseType(expenseTypeId: number, name: string): Promise<{ id: number }> {
    await httpClient.put<undefined>(`${expenseTypesPath}/${String(expenseTypeId)}`, { name })
    return { id: expenseTypeId }
  },

  async expenseTypeAction(expenseTypeId: number, action: 'deactivate' | 'activate'): Promise<void> {
    await httpClient.post<undefined>(`${expenseTypesPath}/${String(expenseTypeId)}/${action}`, {})
  },

  paymentMethods(signal?: AbortSignal): Promise<readonly PaymentMethodSummary[]> {
    return httpClient.get<readonly PaymentMethodSummary[]>(paymentMethodsPath, signal)
  },

  async createPaymentMethod(request: PaymentMethodRequest): Promise<void> {
    await httpClient.post<{ id: number }>(paymentMethodsPath, request)
  },

  async updatePaymentMethod(paymentMethodId: number, request: PaymentMethodRequest): Promise<void> {
    await httpClient.put<undefined>(`${paymentMethodsPath}/${String(paymentMethodId)}`, request)
  },

  async paymentMethodAction(
    paymentMethodId: number,
    action: 'deactivate' | 'activate',
  ): Promise<void> {
    await httpClient.post<undefined>(
      `${paymentMethodsPath}/${String(paymentMethodId)}/${action}`,
      {},
    )
  },
}
