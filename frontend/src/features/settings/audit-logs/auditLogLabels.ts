import { formatDateTime } from '../../../shared/format/dateTime'
import { formatDecimal, groupThousands } from '../../../shared/format/money'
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
  LOGIN: 'Đăng nhập',
  TEMPORARILY_LOCK_USER: 'Khoá tạm vì sai mật khẩu 5 lần',
  CREATE_CATEGORY: 'Thêm thư mục',
  UPDATE_CATEGORY: 'Sửa thư mục',
  REORDER_CATEGORY: 'Đổi thứ tự thư mục',
  DELETE_CATEGORY: 'Xoá thư mục',
  CREATE_PRODUCT: 'Thêm sản phẩm',
  UPDATE_PRODUCT: 'Sửa sản phẩm',
  DELETE_PRODUCT: 'Xoá sản phẩm',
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
  /** Chữ khi trường trống, nếu trống có nghĩa riêng (thư mục cha trống là thư mục cấp 1). */
  readonly emptyLabel?: string
  /** Đổi giá trị sang cách viết trên màn, ví dụ tiền 280000 thành 280.000đ (8.5). */
  readonly format?: (text: string) => string
}

const moneyField = (label: string): FieldLabel => ({
  label,
  format: (text) => `${groupThousands(text)}đ`,
})
const yesNo = { true: 'Có', false: 'Không' }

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
    // Đăng nhập, khoá tạm (mục 11.5)
    deviceName: { label: 'Máy', emptyLabel: 'Không rõ' },
    deviceCode: { label: 'Mã máy' },
    lockedUntil: { label: 'Khoá đến', format: formatDateTime },
  },
  // Thư mục (M10); bảng của car-wash nhưng chỉ là tên trường, không import car-wash
  categories: {
    name: { label: 'Tên thư mục' },
    parentId: { label: 'Mã thư mục cha', emptyLabel: 'Không có' },
    parentName: { label: 'Thư mục cha', emptyLabel: 'Không có, là thư mục cấp 1' },
    isHidden: { label: 'Trạng thái', valueLabels: { true: 'Đã ẩn', false: 'Đang hiện' } },
    sortOrder: { label: 'Thứ tự' },
  },
  // Sản phẩm (M11)
  products: {
    code: { label: 'Mã' },
    name: { label: 'Tên sản phẩm' },
    categoryId: { label: 'Mã thư mục' },
    categoryName: { label: 'Thư mục' },
    salePrice: moneyField('Giá bán'),
    discountType: {
      label: 'Kiểu giảm',
      valueLabels: { AMOUNT: 'VNĐ', PERCENT: '%' },
      emptyLabel: 'Không giảm',
    },
    discountAmount: { ...moneyField('Giảm VNĐ'), emptyLabel: 'Không có' },
    discountPercent: {
      label: 'Giảm %',
      emptyLabel: 'Không có',
      format: (text) => `${formatDecimal(text)}%`,
    },
    unit: { label: 'Đơn vị', emptyLabel: 'Không có' },
    allowsFractionalQuantity: { label: 'Cho phép số lượng lẻ', valueLabels: yesNo },
    requiresPriceAtSale: { label: 'Nhập giá khi bán', valueLabels: yesNo },
    costPrice: { label: 'Giá vốn', format: (text) => `${formatDecimal(text)}đ` },
    status: {
      label: 'Trạng thái',
      valueLabels: { ON_SALE: 'Đang bán', DISCONTINUED: 'Ngừng bán' },
    },
  },
}

const emptyValueLabel = '(trống)'

export function fieldLabel(entityType: string, field: string): string {
  return fieldLabels[entityType]?.[field]?.label ?? field
}

export function valueLabel(entityType: string, field: string, value: unknown): string {
  if (value === null || value === undefined || value === '') {
    return fieldLabels[entityType]?.[field]?.emptyLabel ?? emptyValueLabel
  }
  const text = typeof value === 'string' ? value : JSON.stringify(value)
  const labels = fieldLabels[entityType]?.[field]
  return labels?.valueLabels?.[text] ?? labels?.format?.(text) ?? text
}
