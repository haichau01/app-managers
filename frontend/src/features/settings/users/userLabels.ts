import type { UserRole } from '../../auth/userRole'
import type { UserStatus } from './usersApi'

// Chữ trên màn theo mục 2.1 và 9.3 (CHU_TIEM, THU_NGAN; HOAT_DONG, KHOA)
export const roleLabels: Readonly<Record<UserRole, string>> = {
  OWNER: 'Chủ tiệm',
  CASHIER: 'Thu ngân',
  SUPER_ADMIN: 'Cấp cao nhất',
  PROPERTY_MANAGER: 'Quản lý nhà trọ',
  ADMINISTRATOR: 'Quản trị',
}

/** Vai trò làm được gì, hiện khi chọn vai trò cho một tài khoản. */
export const roleHints: Readonly<Record<UserRole, string>> = {
  OWNER: 'Quản lý rửa xe: xem, thêm, sửa, xoá, báo cáo',
  CASHIER: 'Chỉ bán hàng và thu tiền rửa xe',
  SUPER_ADMIN: 'Mọi quyền',
  PROPERTY_MANAGER: 'Chỉ nhà trọ được giao: xem, thêm, sửa, xoá, thu tiền',
  ADMINISTRATOR: 'Mọi quyền: quản trị, rửa xe và tất cả nhà trọ',
}

export const statusLabels: Readonly<Record<UserStatus, string>> = {
  ACTIVE: 'Đang dùng',
  LOCKED: 'Đã khoá',
}
