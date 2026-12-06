/** Đường dẫn các màn bán hàng; app khai cùng giá trị ở pages.ts cho menu. */
export const newOrderPath = '/orders/new'
export const cartPath = `${newOrderPath}/cart`
export const checkoutPath = `${newOrderPath}/checkout`
export const ordersPath = '/orders'
/** M08 tab Đang chờ: Lưu tạm, huỷ đơn lưu tạm xong thì về đây (M04). */
export const draftsListPath = `${ordersPath}?tab=DRAFTS`

/** Tham số M11 nhận để lưu xong quay về đơn đang nhập (F09). */
export const returnToParam = 'returnTo'
