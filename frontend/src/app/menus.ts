import type { UserRole } from '../features/auth/userRole'
import { appPages, menuPages } from './pages'

export interface MenuItem {
  readonly path: string
  readonly label: string
}

/** Menu theo vai trò và thiết bị, đúng mục 3.2. Tạo đơn tách riêng vì là nút chính (mục 8.3). */
export interface RoleMenu {
  readonly before: readonly MenuItem[]
  readonly createOrder: MenuItem
  readonly after: readonly MenuItem[]
}

function item(
  page: { readonly path: string; readonly title: string },
  label = page.title,
): MenuItem {
  return { path: page.path, label }
}

// Điện thoại và màn dưới 1.200 px: menu dưới, Tạo đơn là nút giữa
export const bottomMenus: Readonly<Record<UserRole, RoleMenu>> = {
  OWNER: {
    before: [item(appPages.overview), item(appPages.orders)],
    createOrder: item(appPages.newOrder, 'Tạo đơn'),
    after: [item(appPages.cashbook), item(menuPages.more)],
  },
  CASHIER: {
    before: [item(appPages.overview), item(appPages.orders)],
    createOrder: item(appPages.newOrder, 'Tạo đơn'),
    after: [item(appPages.customers), item(menuPages.account)],
  },
}

// Từ 1.200 px: menu ngang
export const topMenus: Readonly<Record<UserRole, RoleMenu>> = {
  OWNER: {
    before: [
      item(appPages.overview),
      item(appPages.orders),
      item(appPages.products),
      item(appPages.inventory),
      item(appPages.customers),
      item(appPages.cashbook),
      item(appPages.reports),
      item(appPages.settings),
    ],
    createOrder: item(appPages.newOrder),
    after: [],
  },
  CASHIER: {
    before: [item(appPages.overview), item(appPages.orders), item(appPages.customers)],
    createOrder: item(appPages.newOrder),
    after: [item(menuPages.account)],
  },
}

// Mục "Thêm" của chủ tiệm; Đăng xuất là nút ở cuối danh sách (MenuListPage), không phải trang
export const moreMenuItems: readonly MenuItem[] = [
  item(appPages.categories),
  item(appPages.products),
  item(appPages.customers),
  item(appPages.inventory),
  item(appPages.reports),
  item(appPages.settings),
  item(appPages.changePassword),
]

// "Tài khoản tôi" chỉ có đổi mật khẩu và đăng xuất (nút ở cuối danh sách)
export const accountMenuItems: readonly MenuItem[] = [item(appPages.changePassword)]

// Menu ngang của chủ tiệm (3.2) không có chỗ cho Đổi mật khẩu, Đăng xuất nên có mục Thêm ở góc phải (T20);
// thu ngân đã có mục Tài khoản tôi (mục 3.2)
export const hasTopAccountMenu: Readonly<Record<UserRole, boolean>> = {
  OWNER: true,
  CASHIER: false,
}
