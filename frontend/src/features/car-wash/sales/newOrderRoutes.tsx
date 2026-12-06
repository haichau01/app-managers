import type { RouteObject } from 'react-router'
import { CartPage } from './ui/CartPage'
import { NewOrderPage } from './ui/NewOrderPage'

/** Trang con của Tạo đơn hàng (M03, M04); app gắn dưới đường dẫn của mục Tạo đơn hàng. */
export const newOrderRoutes: RouteObject[] = [
  { index: true, element: <NewOrderPage /> },
  { path: 'cart', element: <CartPage /> },
]
