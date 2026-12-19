import type { PageBack } from './PageHeader'

/** Trang "Thêm" của chủ tiệm trên điện thoại (mục 3.2). */
export const morePath = '/more'

/** Mũi tên quay lại của các trang mở từ "Thêm" (Danh mục, Hàng hoá, Tồn kho...). */
export const backToMore: PageBack = { to: morePath, label: 'Thêm', isPhoneOnly: true }
