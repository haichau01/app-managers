import type { RouteObject } from 'react-router'
import { OrderDetailPage } from './ui/OrderDetailPage'
import { OrdersPage } from './ui/OrdersPage'
import { PaymentSuccessPage } from './ui/PaymentSuccessPage'

/** Trang con của Đơn hàng (M07, M08, M09); app gắn dưới đường dẫn của mục Đơn hàng. */
export const ordersRoutes: RouteObject[] = [
  { index: true, element: <OrdersPage /> },
  { path: ':orderId', element: <OrderDetailPage /> },
  { path: ':orderId/paid', element: <PaymentSuccessPage /> },
]
