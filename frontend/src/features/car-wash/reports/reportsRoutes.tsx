import type { RouteObject } from 'react-router'
import { CategoryReportPage } from './CategoryReportPage'
import { ExpenseReportPage } from './ExpenseReportPage'
import { ProductInvoicesPage } from './ProductInvoicesPage'
import { ProductReportPage } from './ProductReportPage'
import { PrintPage } from '../exports/PrintPage'

/** Trang con của Báo cáo (M15–M17, M27) và bản in của M19; app gắn dưới đường dẫn của mục Báo cáo. */
export const reportsRoutes: RouteObject[] = [
  { index: true, element: <CategoryReportPage /> },
  { path: 'products', element: <ProductReportPage /> },
  { path: 'products/:productId', element: <ProductInvoicesPage /> },
  { path: 'expenses', element: <ExpenseReportPage /> },
  { path: 'print', element: <PrintPage /> },
]
