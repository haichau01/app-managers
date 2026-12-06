import type { RouteObject } from 'react-router'
import { CategoryReportPage } from './CategoryReportPage'
import { ProductInvoicesPage } from './ProductInvoicesPage'
import { ProductReportPage } from './ProductReportPage'

/** Trang con của Báo cáo (M15–M17); app gắn dưới đường dẫn của mục Báo cáo. */
export const reportsRoutes: RouteObject[] = [
  { index: true, element: <CategoryReportPage /> },
  { path: 'products', element: <ProductReportPage /> },
  { path: 'products/:productId', element: <ProductInvoicesPage /> },
]
