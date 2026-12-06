/** Kết quả xem trước ở M22; máy chủ tính lại (6.5 quy tắc 3). */
export type DebtCollectionPreview =
  | {
      readonly ok: true
      /** Số trừ vào nợ, cũng là số ghi vào quỹ. */
      readonly collected: bigint
      readonly changeAmount: bigint
      readonly remainingAfter: bigint
    }
  | { readonly ok: false; readonly reason: string }

/**
 * 6.5 quy tắc 3: số tiền lớn hơn 0 và không vượt nợ (của khách, hoặc của hoá đơn được chọn). Tiền mặt khách đưa dư thì
 * thối lại, chỉ giữ phần trừ nợ; chuyển khoản không được vượt nợ.
 * @param debtLimit Nợ được phép trừ: nợ của khách, hoặc còn nợ của hoá đơn được chọn.
 * @param customerDebt Nợ của khách trước khi thu, để tính còn nợ sau khi thu.
 */
export function previewDebtCollection(
  received: bigint,
  isCash: boolean,
  debtLimit: bigint,
  customerDebt: bigint,
): DebtCollectionPreview {
  if (debtLimit <= 0n) {
    return { ok: false, reason: 'Không còn nợ để thu' }
  }
  if (received <= 0n) {
    return { ok: false, reason: 'Nhập số tiền lớn hơn 0' }
  }
  if (!isCash && received > debtLimit) {
    return { ok: false, reason: 'Chuyển khoản không được vượt số còn nợ' }
  }
  const collected = received < debtLimit ? received : debtLimit
  return {
    ok: true,
    collected,
    changeAmount: received - collected,
    remainingAfter: customerDebt - collected,
  }
}
