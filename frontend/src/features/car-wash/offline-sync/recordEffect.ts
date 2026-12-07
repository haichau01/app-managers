/** Ghi đơn vướng thì hoá đơn ra sao (mục 4.10, quy tắc 8), để hiện trước khi ghi (M25). */
export type RecordEffect =
  | { readonly kind: 'EXACT'; readonly invoiceAmount: bigint }
  /** Thu dư: hoá đơn ghi số máy chủ tính, phần dư thành phiếu thu khác. */
  | { readonly kind: 'EXCESS'; readonly invoiceAmount: bigint; readonly excess: bigint }
  /** Thu thiếu: cộng phần thiếu vào giảm cả đơn, hoá đơn bằng số thực giữ. */
  | { readonly kind: 'SHORTFALL'; readonly invoiceAmount: bigint; readonly extraDiscount: bigint }

export function recordEffectOf(amountKept: number, serverAmountDue: number): RecordEffect {
  const kept = BigInt(amountKept)
  const server = BigInt(serverAmountDue)
  if (kept > server) {
    return { kind: 'EXCESS', invoiceAmount: server, excess: kept - server }
  }
  if (kept < server) {
    return { kind: 'SHORTFALL', invoiceAmount: kept, extraDiscount: server - kept }
  }
  return { kind: 'EXACT', invoiceAmount: kept }
}
