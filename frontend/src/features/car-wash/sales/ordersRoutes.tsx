import type { RouteObject } from 'react-router'
import { PaymentSuccessPage } from './ui/PaymentSuccessPage'

/** Trang con của Đơn hàng; app gắn dưới đường dẫn của mục Đơn hàng. */
export const ordersRoutes: RouteObject[] = [
  { path: ':orderId/paid', element: <PaymentSuccessPage /> },
]
