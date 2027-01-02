import type { UserRole } from '../features/auth/userRole'
import { morePath } from '../shared/morePage'
import { homePath } from '../shared/homePath'

/** Giai đoạn có màn này (mục 13.1). Trang chưa làm hiện câu báo, để menu đúng mục 3.2 ngay từ đầu. */
export type Phase = 1 | 2 | 3 | 4 | 5

export interface AppPage {
  readonly path: string
  readonly title: string
  /**
   * Vai trò được mở trang này. Menu liệt kê theo mục 3.2 ở menus.ts; test kiểm tra mục trong menu đều mở được.
   * Máy chủ vẫn kiểm tra quyền của từng API (mục 2.2).
   */
  readonly allowedRoles: readonly UserRole[]
  readonly readyInPhase: Phase
}

const everyone: readonly UserRole[] = ['OWNER', 'CASHIER', 'SUPER_ADMIN', 'ADMINISTRATOR']
// Quản trị, cấp cao nhất có mọi quyền của chủ tiệm (bảng 2.2)
export const ownerOnly: readonly UserRole[] = ['OWNER', 'SUPER_ADMIN', 'ADMINISTRATOR']
// Bản sao lưu và nhật ký (mục 2.1, 2.2, 4.11)
export const superAdminOnly: readonly UserRole[] = ['SUPER_ADMIN', 'ADMINISTRATOR']

export const appPages = {
  overview: { path: homePath, title: 'Tổng quan', allowedRoles: everyone, readyInPhase: 4 },
  orders: { path: '/orders', title: 'Đơn hàng', allowedRoles: everyone, readyInPhase: 2 },
  newOrder: { path: '/orders/new', title: 'Tạo đơn hàng', allowedRoles: everyone, readyInPhase: 2 },
  // Giai đoạn 2 có phần không nợ của M21 (F40); nợ có ở giai đoạn 3
  customers: { path: '/customers', title: 'Khách hàng', allowedRoles: everyone, readyInPhase: 2 },
  cashbook: { path: '/cashbook', title: 'Sổ quỹ', allowedRoles: ownerOnly, readyInPhase: 3 },
  categories: { path: '/categories', title: 'Danh mục', allowedRoles: ownerOnly, readyInPhase: 1 },
  products: { path: '/products', title: 'Hàng hoá', allowedRoles: ownerOnly, readyInPhase: 1 },
  inventory: { path: '/inventory', title: 'Tồn kho', allowedRoles: ownerOnly, readyInPhase: 3 },
  reports: { path: '/reports', title: 'Báo cáo', allowedRoles: ownerOnly, readyInPhase: 4 },
  trash: { path: '/trash', title: 'Thùng rác', allowedRoles: ownerOnly, readyInPhase: 5 },
  settings: { path: '/settings', title: 'Cài đặt', allowedRoles: ownerOnly, readyInPhase: 1 },
  // M26, làm ở giai đoạn 5 (tài liệu 1.45)
  backup: {
    path: '/backup',
    title: 'Sao lưu dữ liệu',
    allowedRoles: superAdminOnly,
    readyInPhase: 5,
  },
  changePassword: {
    path: '/account/password',
    title: 'Đổi mật khẩu',
    allowedRoles: everyone,
    readyInPhase: 1,
  },
} as const satisfies Record<string, AppPage>

/** Trang chỉ là danh sách liên kết, có sẵn từ bước 5. */
export const menuPages = {
  more: { path: morePath, title: 'Thêm', allowedRoles: ownerOnly },
  /** Mọi việc quản trị của cả hai phần, gom một chỗ (mục 3.2). */
  administration: { path: '/administration', title: 'Quản trị', allowedRoles: superAdminOnly },
  account: { path: '/account', title: 'Tài khoản tôi', allowedRoles: everyone },
} as const satisfies Record<string, Omit<AppPage, 'readyInPhase'>>

export function canOpen(page: { readonly allowedRoles: readonly UserRole[] }, role: UserRole) {
  return page.allowedRoles.includes(role)
}
