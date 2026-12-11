// Vai trò người dùng, cùng giá trị với API (.claude/glossary.md: CHU_TIEM, THU_NGAN)
export type UserRole = 'OWNER' | 'CASHIER'

// Người quản lý tiệm rửa xe: trang quản trị, tổng nợ, giá vốn, đơn của người khác (bảng 2.2).
// Nơi duy nhất so vai trò, để thêm vai trò mới chỉ sửa ở đây (kế hoạch module phòng trọ, L5)
export function canManageCarWash(role: UserRole): boolean {
  return role === 'OWNER'
}
