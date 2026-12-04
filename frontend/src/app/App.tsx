import { createBrowserRouter, RouterProvider } from 'react-router'
import type { UserRole } from '../features/auth/userRole'
import { createAppRoutes } from './routes'

// Tạm thời: chưa có đăng nhập nên chưa biết vai trò. Bước 6 thay bằng vai trò trong phiên đăng nhập
// (người dùng chọn 05/12/2026 tạm hiện menu chủ tiệm)
const roleUntilLoginExists: UserRole = 'OWNER'

const router = createBrowserRouter(createAppRoutes(roleUntilLoginExists))

export function App() {
  return <RouterProvider router={router} />
}
