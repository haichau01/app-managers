import type { RouteObject } from 'react-router'
import { UserCreatePage } from './UserCreatePage'
import { UserDetailPage } from './UserDetailPage'
import { UserEditPage } from './UserEditPage'
import { UserResetPasswordPage } from './UserResetPasswordPage'
import { UsersPage } from './UsersPage'

/** Trang con của mục Người dùng (M20); app gắn dưới đường dẫn của mục. */
export const usersRoutes: RouteObject[] = [
  { index: true, element: <UsersPage /> },
  { path: 'new', element: <UserCreatePage /> },
  { path: ':userId', element: <UserDetailPage /> },
  { path: ':userId/edit', element: <UserEditPage /> },
  { path: ':userId/reset-password', element: <UserResetPasswordPage /> },
]
