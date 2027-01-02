// Vai trò người dùng, cùng giá trị với API (docs/design/glossary.md: CHU_TIEM, THU_NGAN, cấp cao nhất, quản lý khu, quản trị)
export type UserRole = 'OWNER' | 'CASHIER' | 'SUPER_ADMIN' | 'PROPERTY_MANAGER' | 'ADMINISTRATOR'

/** Vai trò vào được rửa xe (bảng 2.2). Quản lý khu chỉ vào phòng trọ (mục 17.2). */
export type CarWashRole = Exclude<UserRole, 'PROPERTY_MANAGER'>

/** Tài khoản của tiệm, thấy và sửa được ở trang quản trị rửa xe (M20, bảng 2.2). */
export const shopAccountRoles: readonly UserRole[] = ['CASHIER', 'OWNER', 'ADMINISTRATOR']

export function isCarWashRole(role: UserRole): role is CarWashRole {
  return role !== 'PROPERTY_MANAGER'
}

// Người quản lý tiệm rửa xe: trang quản trị, tổng nợ, giá vốn, đơn của người khác (bảng 2.2); cấp cao nhất có mọi quyền
// của chủ tiệm. Nơi duy nhất so vai trò, để thêm vai trò mới chỉ sửa ở đây
export function canManageCarWash(role: UserRole): boolean {
  return role === 'OWNER' || hasEveryRight(role)
}

/** Quản trị và cấp cao nhất: mọi quyền ở cả rửa xe và nhà trọ (mục 2.1). */
export function hasEveryRight(role: UserRole): boolean {
  return role === 'SUPER_ADMIN' || role === 'ADMINISTRATOR'
}

/** Tải, nạp bản sao lưu (mục 2.1, 4.11). */
export function canBackUpData(role: UserRole): boolean {
  return hasEveryRight(role)
}

/** Xoá mềm hàng hoá đã có lịch sử (F06, bảng 2.2). */
export function canSoftDeleteProducts(role: UserRole): boolean {
  return hasEveryRight(role)
}

/** Xoá, khôi phục hoá đơn rửa xe và nhà trọ (F54, PF26). */
export function canDeleteInvoices(role: UserRole): boolean {
  return hasEveryRight(role)
}

/** Đổi vai trò tài khoản của tiệm (bảng 2.2, 1.37). */
export function canChangeRoles(role: UserRole): boolean {
  return hasEveryRight(role)
}

/** Chủ tiệm chỉ đặt lại mật khẩu cho thu ngân, quản trị cho mọi tài khoản của tiệm (bảng 2.2, 1.37). */
export function canResetPasswordOf(role: UserRole, targetRole: UserRole): boolean {
  return hasEveryRight(role) || targetRole === 'CASHIER'
}

/** Vai trò chọn được khi thêm tài khoản ở M20: chủ tiệm chỉ tạo mới thu ngân, quản trị tạo mọi vai trò của tiệm (bảng 2.2). */
export function rolesCreatableBy(role: UserRole): readonly UserRole[] {
  return hasEveryRight(role) ? shopAccountRoles : ['CASHIER']
}
