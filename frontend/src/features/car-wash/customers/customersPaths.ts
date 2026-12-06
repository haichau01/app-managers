/** Đường dẫn các màn khách hàng; app khai cùng giá trị ở pages.ts cho menu. */
export const customersPath = '/customers'

export function customerDetailPath(customerId: number): string {
  return `${customersPath}/${String(customerId)}`
}

/** M22. Mở từ M09 thì kèm hoá đơn để điền nợ của hoá đơn đó. */
export function collectDebtPath(customerId: number, orderId: number | null): string {
  const path = `${customerDetailPath(customerId)}/collect`
  return orderId === null ? path : `${path}?orderId=${String(orderId)}`
}
