import { httpClient } from '../../../shared/api/httpClient'

export type FundKind = 'CASH' | 'BANK_ACCOUNT'
export type PaymentMethodKind = 'CASH' | 'BANK_TRANSFER'

/** Một quỹ ở M13, đúng `FundSummary`. Chưa có số dư (giai đoạn 2). */
export interface FundSummary {
  readonly id: number
  readonly name: string
  readonly kind: FundKind
  readonly bankName: string | null
  readonly accountNumber: string | null
  readonly isDefault: boolean
  readonly isActive: boolean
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

export const fundsQueryKey = ['car-wash', 'funds'] as const
export const paymentMethodsQueryKey = ['car-wash', 'payment-methods'] as const

const fundsPath = '/api/car-wash/funds'
const paymentMethodsPath = '/api/car-wash/payment-methods'

/** API quỹ và hình thức thanh toán, chỉ chủ tiệm (bảng 2.2). */
export const cashbookApi = {
  funds(signal?: AbortSignal): Promise<readonly FundSummary[]> {
    return httpClient.get<readonly FundSummary[]>(fundsPath, signal)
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
