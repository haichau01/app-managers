import type { ReactNode } from 'react'
import type { CarWashRole } from '../features/auth/userRole'
import { appPages, menuPages } from './pages'

export interface MenuItem {
  readonly path: string
  readonly label: string
  /** Biểu tượng của mục ngoài rửa xe; bỏ trống thì lấy theo đường dẫn (NavIcon). */
  readonly icon?: ReactNode
  /** Dòng nhỏ dưới tên mục, ví dụ nhắc tải bản sao lưu. */
  readonly note?: string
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
const ownerBottomMenu: RoleMenu = {
  before: [item(appPages.overview), item(appPages.orders)],
  createOrder: item(appPages.newOrder, 'Tạo đơn'),
  after: [item(appPages.cashbook), item(menuPages.more)],
}

// Quản trị, cấp cao nhất có mọi quyền của chủ tiệm, nên cùng menu (bảng 2.2)
export const bottomMenus: Readonly<Record<CarWashRole, RoleMenu>> = {
  OWNER: ownerBottomMenu,
  SUPER_ADMIN: ownerBottomMenu,
  ADMINISTRATOR: ownerBottomMenu,
  CASHIER: {
    before: [item(appPages.overview), item(appPages.orders)],
    createOrder: item(appPages.newOrder, 'Tạo đơn'),
    // Nhãn ngắn cho vừa một dòng dưới biểu tượng; trang vẫn tên Tài khoản tôi (mục 3.2, sửa ở 1.29)
    after: [item(appPages.customers), item(menuPages.account, 'Tài khoản')],
  },
}

// Từ 1.200 px: menu ngang một hàng; Danh mục, Hàng hoá, Tồn kho ít dùng nên ở nút Thêm ▾ (mục 3.2, sửa ở 1.39)
const ownerTopMenu: RoleMenu = {
  before: [
    item(appPages.overview),
    item(appPages.orders),
    item(appPages.customers),
    item(appPages.cashbook),
    item(appPages.reports),
  ],
  createOrder: item(appPages.newOrder),
  // Cài đặt ở nút tài khoản góc phải (mục 3.2, sửa ở 1.28)
  after: [],
}

export const topMenus: Readonly<Record<CarWashRole, RoleMenu>> = {
  OWNER: ownerTopMenu,
  SUPER_ADMIN: ownerTopMenu,
  ADMINISTRATOR: ownerTopMenu,
  CASHIER: {
    before: [item(appPages.overview), item(appPages.orders), item(appPages.customers)],
    createOrder: item(appPages.newOrder),
    // Đổi mật khẩu, Đăng xuất ở nút tài khoản góc phải, như chủ tiệm (mục 3.2, T27)
    after: [],
  },
}

// Nút Thêm ▾ trên menu ngang; thu ngân không có
const ownerTopMoreItems = [
  item(appPages.categories),
  item(appPages.products),
  item(appPages.inventory),
  item(appPages.trash),
]

export const topMoreMenus: Readonly<Record<CarWashRole, readonly MenuItem[]>> = {
  OWNER: ownerTopMoreItems,
  SUPER_ADMIN: ownerTopMoreItems,
  ADMINISTRATOR: ownerTopMoreItems,
  CASHIER: [],
}

// Mục "Thêm" của chủ tiệm; Đăng xuất là nút ở cuối danh sách (MenuListPage), không phải trang
export const moreMenuItems: readonly MenuItem[] = [
  item(appPages.categories),
  item(appPages.products),
  item(appPages.customers),
  item(appPages.inventory),
  item(appPages.reports),
  item(appPages.trash),
  item(appPages.settings),
  item(appPages.changePassword),
]

// "Tài khoản tôi" chỉ có đổi mật khẩu và đăng xuất (nút ở cuối danh sách)
export const accountMenuItems: readonly MenuItem[] = [item(appPages.changePassword)]
