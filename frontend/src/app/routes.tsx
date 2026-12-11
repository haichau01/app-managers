import type { ReactNode } from 'react'
import { Outlet, type RouteObject } from 'react-router'
import { ChangePasswordPage } from '../features/auth/ChangePasswordPage'
import { OverviewPage } from '../features/car-wash/overview/OverviewPage'
import { cashbookRoutes } from '../features/car-wash/cashbook/cashbookRoutes'
import { categoriesRoutes } from '../features/car-wash/catalog/categories/categoriesRoutes'
import { productsRoutes } from '../features/car-wash/catalog/products/productsRoutes'
import { customersRoutes } from '../features/car-wash/customers/customersRoutes'
import { inventoryRoutes } from '../features/car-wash/inventory/inventoryRoutes'
import { reportsRoutes } from '../features/car-wash/reports/reportsRoutes'
import { newOrderRoutes } from '../features/car-wash/sales/newOrderRoutes'
import { ordersRoutes } from '../features/car-wash/sales/ordersRoutes'
import { isCarWashRole, type CarWashRole, type UserRole } from '../features/auth/userRole'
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
import { SettingsIndexHint, SettingsLayout } from './settings/SettingsLayout'
import { RentalHomePage } from '../features/rental/RentalHomePage'
import { settingsSections } from './settings/settingsSections'

// Màn đã làm; trang còn lại hiện câu báo giai đoạn sẽ có
const builtPages = new Map<string, ReactNode>([
  [appPages.changePassword.path, <ChangePasswordPage />],
  [appPages.overview.path, <OverviewPage />],
])

// Màn đã làm có trang con (thêm, chi tiết...); gắn cả cây đường dẫn dưới trang
const builtPagesWithChildren = new Map<string, RouteObject[]>([
  [appPages.categories.path, categoriesRoutes],
  [appPages.products.path, productsRoutes],
  [appPages.newOrder.path, newOrderRoutes],
  [appPages.orders.path, ordersRoutes],
  [appPages.customers.path, customersRoutes],
  [appPages.cashbook.path, cashbookRoutes],
  [appPages.inventory.path, inventoryRoutes],
  [appPages.reports.path, reportsRoutes],
])

/** Đường dẫn theo vai trò: quản lý khu chỉ vào phòng trọ, không vào rửa xe (mục 17.2). */
export function createRoutesFor(role: UserRole): RouteObject[] {
  return isCarWashRole(role)
    ? createAppRoutes(role)
    : [{ path: '*', element: <RentalHomePage />, errorElement: <RouteErrorPage /> }]
}

/** Mọi đường dẫn rửa xe theo vai trò. Mở mục không thuộc vai trò thì báo không có quyền (mục 7.0). */
export function createAppRoutes(role: CarWashRole): RouteObject[] {
  const onlyFor = (page: { readonly allowedRoles: readonly UserRole[] }, element: ReactNode) =>
    canOpen(page, role) ? element : <ForbiddenPage />

  // Cài đặt có trang con theo mục (M20), nên khai riêng
  const pagesWithoutChildren = Object.values(appPages).filter(
    (page) => page.path !== appPages.settings.path && !builtPagesWithChildren.has(page.path),
  )
  const pagesWithChildren = Object.values(appPages).flatMap((page) => {
    const children = builtPagesWithChildren.get(page.path)
    return children ? [{ page, children }] : []
  })

  return [
    {
      element: <AppLayout role={role} />,
      errorElement: <RouteErrorPage />,
      children: [
        ...pagesWithoutChildren.map((page) => ({
          path: page.path,
          element: onlyFor(page, builtPages.get(page.path) ?? <ComingSoonPage page={page} />),
        })),
        ...pagesWithChildren.map(({ page, children }) => ({
          path: page.path,
          // Thu ngân thấy không có quyền, không vẽ trang con nào
          element: onlyFor(page, <Outlet />),
          children,
        })),
        {
          path: appPages.settings.path,
          element: onlyFor(appPages.settings, <SettingsLayout />),
          children: [
            { index: true, element: <SettingsIndexHint /> },
            ...settingsSections.map((section) =>
              section.children
                ? { path: section.path, children: section.children }
                : {
                    path: section.path,
                    element: section.element ?? <ComingSoonPage page={section.page} />,
                  },
            ),
          ],
        },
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
