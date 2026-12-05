import type { ReactNode } from 'react'
import type { RouteObject } from 'react-router'
import { ChangePasswordPage } from '../features/auth/ChangePasswordPage'
import type { UserRole } from '../features/auth/userRole'
import { AppLayout } from './AppLayout'
import { accountMenuItems, moreMenuItems } from './menus'
import { appPages, canOpen, menuPages } from './pages'
import {
  ComingSoonPage,
  ForbiddenPage,
  MenuListPage,
  NotFoundPage,
  RouteErrorPage,
} from './placeholderPages'

// Màn đã làm; trang còn lại hiện câu báo giai đoạn sẽ có
const builtPages = new Map<string, ReactNode>([
  [appPages.changePassword.path, <ChangePasswordPage />],
])

/** Mọi đường dẫn của app theo vai trò. Mở mục không thuộc vai trò thì báo không có quyền (mục 7.0). */
export function createAppRoutes(role: UserRole): RouteObject[] {
  const onlyFor = (page: { readonly allowedRoles: readonly UserRole[] }, element: ReactNode) =>
    canOpen(page, role) ? element : <ForbiddenPage />

  return [
    {
      element: <AppLayout role={role} />,
      errorElement: <RouteErrorPage />,
      children: [
        ...Object.values(appPages).map((page) => ({
          path: page.path,
          element: onlyFor(page, builtPages.get(page.path) ?? <ComingSoonPage page={page} />),
        })),
        {
          path: menuPages.more.path,
          element: onlyFor(
            menuPages.more,
            <MenuListPage title={menuPages.more.title} items={moreMenuItems} />,
          ),
        },
        {
          path: menuPages.account.path,
          element: onlyFor(
            menuPages.account,
            <MenuListPage title={menuPages.account.title} items={accountMenuItems} />,
          ),
        },
        { path: '*', element: <NotFoundPage /> },
      ],
    },
  ]
}
