import type { PaymentMethodKind } from './cashbookApi'

const paymentMethodKindLabels: Record<PaymentMethodKind, string> = {
  CASH: 'Tiền mặt',
  BANK_TRANSFER: 'Chuyển khoản',
}

export function paymentMethodKindLabel(kind: PaymentMethodKind): string {
  return paymentMethodKindLabels[kind]
}

export const paymentMethodKinds: readonly PaymentMethodKind[] = ['CASH', 'BANK_TRANSFER']

/** M13: chỉ hiện 3 số cuối của số tài khoản. */
export function maskedAccountNumber(accountNumber: string | null): string | null {
  if (accountNumber === null || accountNumber === '') {
    return null
  }
  return `•••${accountNumber.slice(-3)}`
}
