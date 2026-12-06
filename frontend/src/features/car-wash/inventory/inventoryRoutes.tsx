import type { RouteObject } from 'react-router'
import { StockMovementsPage } from './StockMovementsPage'
import { StockPage } from './StockPage'

/** Trang con của Tồn kho (M23, lịch sử nhập xuất); app gắn dưới đường dẫn của mục Tồn kho. */
export const inventoryRoutes: RouteObject[] = [
  { index: true, element: <StockPage /> },
  { path: 'products/:productId', element: <StockMovementsPage /> },
]
