import type { RouteObject } from 'react-router'
import { OfflineSavedPage } from '../offline-sync/OfflineSavedPage'
import { SyncPage } from '../offline-sync/SyncPage'
import { InvoiceTrashPage } from './ui/InvoiceTrashPage'
import { OrderDetailPage } from './ui/OrderDetailPage'
import { OrdersPage } from './ui/OrdersPage'
import { PaymentSuccessPage } from './ui/PaymentSuccessPage'

/** Trang con của Đơn hàng (M07, M08, M09, M25, M28); app gắn dưới đường dẫn của mục Đơn hàng. */
export const ordersRoutes: RouteObject[] = [
  { index: true, element: <OrdersPage /> },
  { path: 'sync', element: <SyncPage /> },
  { path: 'offline/:paymentAttemptId', element: <OfflineSavedPage /> },
  { path: 'trash', element: <InvoiceTrashPage /> },
  { path: ':orderId', element: <OrderDetailPage /> },
  { path: ':orderId/paid', element: <PaymentSuccessPage /> },
]
