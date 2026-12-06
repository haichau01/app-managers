import type { RouteObject } from 'react-router'
import { NewStockDocumentPage } from './NewStockDocumentPage'
import { StockDocumentDetailPage } from './StockDocumentDetailPage'
import { StockMovementsPage } from './StockMovementsPage'
import { StockPage } from './StockPage'

/** Trang con của Tồn kho (M23, lịch sử nhập xuất, M24); app gắn dưới đường dẫn của mục Tồn kho. */
export const inventoryRoutes: RouteObject[] = [
  { index: true, element: <StockPage /> },
  { path: 'products/:productId', element: <StockMovementsPage /> },
  { path: 'documents/new', element: <NewStockDocumentPage /> },
  { path: 'documents/:stockDocumentId', element: <StockDocumentDetailPage /> },
]
