// Vai trò người dùng, cùng giá trị với API (docs/design/glossary.md: CHU_TIEM, THU_NGAN, cấp cao nhất, quản lý khu)
export type UserRole = 'OWNER' | 'CASHIER' | 'SUPER_ADMIN' | 'PROPERTY_MANAGER'

/** Vai trò vào được rửa xe (bảng 2.2). Quản lý khu chỉ vào phòng trọ (mục 17.2). */
export type CarWashRole = Exclude<UserRole, 'PROPERTY_MANAGER'>

/** Tài khoản của tiệm, thấy và sửa được ở trang quản trị rửa xe (M20, bảng 2.2). */
export const shopAccountRoles: readonly UserRole[] = ['CASHIER', 'OWNER']

export function isCarWashRole(role: UserRole): role is CarWashRole {
  return role !== 'PROPERTY_MANAGER'
}

// Người quản lý tiệm rửa xe: trang quản trị, tổng nợ, giá vốn, đơn của người khác (bảng 2.2); cấp cao nhất có mọi quyền
// của chủ tiệm. Nơi duy nhất so vai trò, để thêm vai trò mới chỉ sửa ở đây
export function canManageCarWash(role: UserRole): boolean {
  return role === 'OWNER' || role === 'SUPER_ADMIN'
}

/** Tải, nạp bản sao lưu: chỉ cấp cao nhất (mục 2.1, 4.11). */
export function canBackUpData(role: UserRole): boolean {
  return role === 'SUPER_ADMIN'
}

/** Đổi vai trò tài khoản của tiệm: chỉ cấp cao nhất (bảng 2.2, 1.37). */
export function canChangeRoles(role: UserRole): boolean {
  return role === 'SUPER_ADMIN'
}

/** Chủ tiệm chỉ đặt lại mật khẩu cho thu ngân, cấp cao nhất cho cả chủ tiệm (bảng 2.2, 1.37). */
export function canResetPasswordOf(role: UserRole, targetRole: UserRole): boolean {
  return role === 'SUPER_ADMIN' || targetRole === 'CASHIER'
}

/** Vai trò chọn được khi thêm tài khoản ở M20: chủ tiệm chỉ tạo mới thu ngân, cấp cao nhất tạo cả chủ tiệm (bảng 2.2). */
export function rolesCreatableBy(role: UserRole): readonly UserRole[] {
  return role === 'SUPER_ADMIN' ? shopAccountRoles : ['CASHIER']
}
