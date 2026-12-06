/**
 * Thanh toán kết hợp để xem trước ở M06 (mục 6.1 quy tắc 13–15), giống PaymentSettlement của máy chủ.
 * Còn thiếu thì phải thu đủ hoặc ghi nợ phần còn thiếu (M06, F41).
 */

export interface PaymentSettlement {
  /** Còn thiếu; lớn hơn 0 thì Hoàn tất mờ, trừ khi bật Ghi nợ. */
  shortfall: bigint
  changeAmount: bigint
  /** Tiền mặt ghi vào quỹ = tiền khách đưa − tiền thối. */
  cashKept: bigint
}

export type PaymentSettlementError = 'INVALID_PAYMENT'

export type PaymentSettlementResult =
  | { ok: true; settlement: PaymentSettlement }
  | { ok: false; error: PaymentSettlementError; reason: string }

/** cashReceived là tiền mặt khách đưa, null khi không có khoản tiền mặt. */
export function settlePayment(
  amountDue: bigint,
  cashReceived: bigint | null,
  nonCashAmounts: bigint[],
): PaymentSettlementResult {
  if (
    (cashReceived !== null && cashReceived <= 0n) ||
    nonCashAmounts.some((amount) => amount <= 0n)
  ) {
    return invalid('Mỗi khoản thanh toán phải lớn hơn 0.')
  }
  if (amountDue === 0n && (cashReceived !== null || nonCashAmounts.length > 0)) {
    return invalid('Đơn 0đ không có khoản thanh toán.')
  }

  const nonCashTotal = nonCashAmounts.reduce((total, amount) => total + amount, 0n)
  if (nonCashTotal > amountDue) {
    return invalid('Chuyển khoản và các khoản khác không được vượt số phải trả.')
  }
  if (nonCashTotal === amountDue && cashReceived !== null) {
    return invalid('Các khoản khác đã đủ, không nhập thêm tiền mặt.')
  }

  const cash = cashReceived ?? 0n
  const paid = cash + nonCashTotal
  if (paid < amountDue) {
    return {
      ok: true,
      settlement: { shortfall: amountDue - paid, changeAmount: 0n, cashKept: cash },
    }
  }

  const changeAmount = paid - amountDue
  return { ok: true, settlement: { shortfall: 0n, changeAmount, cashKept: cash - changeAmount } }
}

function invalid(reason: string): PaymentSettlementResult {
  return { ok: false, error: 'INVALID_PAYMENT', reason }
}
