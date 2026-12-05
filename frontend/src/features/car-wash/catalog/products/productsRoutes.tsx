import type { RouteObject } from 'react-router'
import { ProductCreatePage } from './ProductCreatePage'
import { ProductDetailPage } from './ProductDetailPage'
import { ProductEditPage } from './ProductEditPage'
import { ProductsPage } from './ProductsPage'

/** Trang con của M11; app gắn dưới đường dẫn của mục Sản phẩm. */
export const productsRoutes: RouteObject[] = [
  { index: true, element: <ProductsPage /> },
  { path: 'new', element: <ProductCreatePage /> },
  { path: ':productId', element: <ProductDetailPage /> },
  { path: ':productId/edit', element: <ProductEditPage /> },
]
