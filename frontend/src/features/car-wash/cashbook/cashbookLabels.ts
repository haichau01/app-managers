import { formatMoney } from '../../../shared/format/money'
import type { FundDirection, FundEntryKind, PaymentMethodKind } from './cashbookApi'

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

const fundEntryKindLabels: Record<FundEntryKind, string> = {
  SALE: 'Bán hàng',
  DEBT_COLLECTION: 'Thu nợ',
  REFUND: 'Hoàn tiền',
  STOCK_PURCHASE: 'Nhập hàng',
  OTHER_IN: 'Thu khác',
  OTHER_OUT: 'Phiếu chi',
  FUND_TRANSFER: 'Chuyển quỹ',
}

export function fundEntryKindLabel(kind: FundEntryKind): string {
  return fundEntryKindLabels[kind]
}

export const fundEntryKinds: readonly FundEntryKind[] = [
  'SALE',
  'DEBT_COLLECTION',
  'REFUND',
  'STOCK_PURCHASE',
  'OTHER_IN',
  'OTHER_OUT',
  'FUND_TRANSFER',
]

/** Số tiền có dấu: + thu, − chi (M12). */
export function signedAmount(direction: FundDirection, amount: number): string {
  return `${direction === 'IN' ? '+' : '−'}${formatMoney(amount)}`
}
