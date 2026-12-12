import type { UserRole } from '../../auth/userRole'
import type { UserStatus } from './usersApi'

// Chữ trên màn theo mục 2.1 và 9.3 (CHU_TIEM, THU_NGAN; HOAT_DONG, KHOA)
export const roleLabels: Readonly<Record<UserRole, string>> = {
  OWNER: 'Chủ tiệm',
  CASHIER: 'Thu ngân',
  SUPER_ADMIN: 'Cấp cao nhất',
  PROPERTY_MANAGER: 'Quản lý nhà trọ',
}

export const statusLabels: Readonly<Record<UserStatus, string>> = {
  ACTIVE: 'Đang dùng',
  LOCKED: 'Đã khoá',
}
