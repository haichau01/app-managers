import { roleLabels, statusLabels } from '../users/userLabels'
import { usersEntityType, type ActorType } from './auditLogsApi'

// Chữ tiếng Việt cho từng việc ghi nhật ký (.claude/glossary.md, phần "Việc ghi nhật ký"). Việc chưa có chữ thì hiện mã
const actionLabels: Readonly<Record<string, string>> = {
  CREATE_SHOP_SETTINGS: 'Tạo thông tin tiệm',
  UPDATE_SHOP_SETTINGS: 'Sửa thông tin tiệm',
  CREATE_USER: 'Thêm người dùng',
  UPDATE_USER: 'Sửa người dùng',
  LOCK_USER: 'Khoá người dùng',
  UNLOCK_USER: 'Mở khoá người dùng',
  CHANGE_PASSWORD: 'Đổi mật khẩu',
  RESET_PASSWORD: 'Đặt lại mật khẩu',
}

export function actionLabel(action: string): string {
  return actionLabels[action] ?? action
}

// Mục 9.3, nhat_ky.nguon: người dùng thì hiện họ tên; admin chạy lệnh trên máy chủ; hệ thống tự làm
export function actorLabel(actorType: ActorType, userFullName: string | null): string {
  switch (actorType) {
    case 'USER':
      return userFullName ?? 'Không rõ người dùng'
    case 'ADMIN':
      return 'Quản trị máy chủ'
    case 'SYSTEM':
      return 'Hệ thống'
  }
}

interface FieldLabel {
  readonly label: string
  /** Đổi giá trị mã (OWNER, LOCKED) sang chữ trên màn. */
  readonly valueLabels?: Readonly<Record<string, string>>
}

// Tên trường theo bảng bị tác động; trường chưa có chữ thì hiện tên trường
const fieldLabels: Readonly<Record<string, Readonly<Record<string, FieldLabel>>>> = {
  shop_settings: {
    name: { label: 'Tên tiệm' },
    address: { label: 'Địa chỉ' },
    phone: { label: 'Số điện thoại' },
  },
  [usersEntityType]: {
    username: { label: 'Tên đăng nhập' },
    lastName: { label: 'Họ và tên đệm' },
    firstName: { label: 'Tên' },
    role: { label: 'Vai trò', valueLabels: roleLabels },
    status: { label: 'Trạng thái', valueLabels: statusLabels },
  },
}

const emptyValueLabel = '(trống)'

export function fieldLabel(entityType: string, field: string): string {
  return fieldLabels[entityType]?.[field]?.label ?? field
}

export function valueLabel(entityType: string, field: string, value: unknown): string {
  if (value === null || value === undefined || value === '') {
    return emptyValueLabel
  }
  const text = typeof value === 'string' ? value : JSON.stringify(value)
  return fieldLabels[entityType]?.[field]?.valueLabels?.[text] ?? text
}
