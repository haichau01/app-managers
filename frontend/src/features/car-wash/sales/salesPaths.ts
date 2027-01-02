/** Đường dẫn các màn bán hàng; app khai cùng giá trị ở pages.ts cho menu. */
export const newOrderPath = '/orders/new'
export const cartPath = `${newOrderPath}/cart`
export const checkoutPath = `${newOrderPath}/checkout`
export const ordersPath = '/orders'
/** M08 tab Đang chờ: Lưu tạm, huỷ đơn lưu tạm xong thì về đây (M04). */
export const draftsListPath = `${ordersPath}?tab=DRAFTS`

/** Thùng rác hoá đơn (M28). */
export const invoiceTrashPath = `${ordersPath}/trash`

/** Tham số M11 nhận để lưu xong quay về đơn đang nhập (F09). */
export const returnToParam = 'returnTo'

export function orderDetailPath(orderId: number): string {
  return `${ordersPath}/${String(orderId)}`
}

/** M07: chỉ mở sau khi máy chủ xác nhận đã lưu hoá đơn. */
export function paymentSuccessPath(orderId: number): string {
  return `${orderDetailPath(orderId)}/paid`
}
