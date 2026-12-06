import type { RouteObject } from 'react-router'
import { CustomerDetailPage } from './CustomerDetailPage'
import { CustomersPage } from './CustomersPage'

/** Trang con của Khách hàng (M21); app gắn dưới đường dẫn của mục Khách hàng. */
export const customersRoutes: RouteObject[] = [
  { index: true, element: <CustomersPage /> },
  { path: ':customerId', element: <CustomerDetailPage /> },
]
