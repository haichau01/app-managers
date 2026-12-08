import type { RouteObject } from 'react-router'
import { CategoriesPage } from './CategoriesPage'
import { CategoryCreatePage } from './CategoryCreatePage'
import { CategoryDetailPage } from './CategoryDetailPage'
import { CategoryMovePage } from './CategoryMovePage'
import { CategoryRenamePage } from './CategoryRenamePage'

/** Trang con của M10; app gắn dưới đường dẫn của mục Danh mục. */
export const categoriesRoutes: RouteObject[] = [
  { index: true, element: <CategoriesPage /> },
  { path: 'new', element: <CategoryCreatePage /> },
  { path: ':categoryId', element: <CategoryDetailPage /> },
  { path: ':categoryId/rename', element: <CategoryRenamePage /> },
  { path: ':categoryId/move', element: <CategoryMovePage /> },
]
