import { trashKindLabels } from '../../../shared/trash/trashKindLabels'
import { formatDate, formatDateTime } from '../../../shared/format/dateTime'
import { formatDecimal, groupThousands } from '../../../shared/format/money'
import { matchesSearch } from '../../../shared/format/search'
import { roleLabels, statusLabels } from '../users/userLabels'
import type { ActorType } from './auditLogsApi'

/** Bảng người dùng trong nhật ký (mục 9.3): dòng về người dùng thì hiện thêm người bị tác động. */
export const usersEntityType = 'users'

// Chữ tiếng Việt cho từng việc ghi nhật ký (docs/design/glossary.md, phần "Việc ghi nhật ký"). Việc chưa có chữ thì hiện mã
const actionLabels: Readonly<Record<string, string>> = {
  CREATE_SHOP_SETTINGS: 'Tạo thông tin tiệm',
  UPDATE_SHOP_SETTINGS: 'Sửa thông tin tiệm',
  CREATE_USER: 'Thêm người dùng',
  UPDATE_USER: 'Sửa người dùng',
  LOCK_USER: 'Khoá người dùng',
  UNLOCK_USER: 'Mở khoá người dùng',
  DELETE_USER: 'Xoá tài khoản',
  RESTORE_USER: 'Khôi phục tài khoản',
  CHANGE_PASSWORD: 'Đổi mật khẩu',
  RESET_PASSWORD: 'Đặt lại mật khẩu',
  LOGIN: 'Đăng nhập',
  TEMPORARILY_LOCK_USER: 'Khoá tạm vì sai mật khẩu 5 lần',
  CREATE_CATEGORY: 'Thêm danh mục',
  UPDATE_CATEGORY: 'Sửa danh mục',
  REORDER_CATEGORY: 'Đổi thứ tự danh mục',
  DELETE_CATEGORY: 'Xoá danh mục',
  CREATE_PRODUCT: 'Thêm hàng hoá',
  UPDATE_PRODUCT: 'Sửa hàng hoá',
  DELETE_PRODUCT: 'Xoá hàng hoá',
  RESET_TEST_DATA: 'Xoá dữ liệu thử',
  RESET_RENTAL_TEST_DATA: 'Xoá dữ liệu thử nhà trọ',
  DOWNLOAD_CAR_WASH_BACKUP: 'Tải bản sao lưu rửa xe',
  DOWNLOAD_RENTAL_BACKUP: 'Tải bản sao lưu nhà trọ',
  IMPORT_CAR_WASH_BACKUP: 'Nạp bản sao lưu rửa xe',
  IMPORT_RENTAL_BACKUP: 'Nạp bản sao lưu nhà trọ',
  REJECT_CAR_WASH_BACKUP_IMPORT: 'Từ chối nạp bản sao lưu rửa xe',
  REJECT_RENTAL_BACKUP_IMPORT: 'Từ chối nạp bản sao lưu nhà trọ',
  CREATE_FUND: 'Thêm tài khoản nhận tiền',
  UPDATE_FUND: 'Sửa tài khoản, quỹ',
  CREATE_PAYMENT_METHOD: 'Thêm hình thức thanh toán',
  UPDATE_PAYMENT_METHOD: 'Sửa hình thức thanh toán',
  CREATE_EXPENSE_TYPE: 'Thêm loại chi',
  UPDATE_EXPENSE_TYPE: 'Sửa loại chi',
  CREATE_FUND_ENTRY: 'Tạo phiếu quỹ',
  CANCEL_FUND_ENTRY: 'Huỷ phiếu quỹ',
  CREATE_CUSTOMER: 'Thêm khách hàng',
  UPDATE_CUSTOMER: 'Sửa khách hàng',
  CANCEL_DRAFT_ORDER: 'Huỷ đơn lưu tạm',
  CANCEL_INVOICE: 'Huỷ hoá đơn',
  MOVE_TO_TRASH: 'Xoá vào Thùng rác',
  RESTORE_FROM_TRASH: 'Khôi phục từ Thùng rác',
  PURGE_FROM_TRASH: 'Xoá hẳn',
  RECREATE_INVOICE: 'Huỷ và tạo lại hoá đơn',
  RECORD_DEBT: 'Ghi nợ',
  OFFLINE_PRICE_DIFFERS: 'Bán lúc mất mạng theo giá cũ',
  RECORD_PENDING_ORDER: 'Ghi đơn chờ xử lý',
  DISCARD_PENDING_ORDER: 'Bỏ đơn chờ xử lý',
  CREATE_DEBT_RECEIPT: 'Thu nợ',
  CANCEL_DEBT_RECEIPT: 'Huỷ phiếu thu nợ',
  CREATE_STOCK_DOCUMENT: 'Tạo phiếu kho',
  CANCEL_STOCK_DOCUMENT: 'Huỷ phiếu nhập',
  // Phòng trọ (PM14, PM15)
  CREATE_PROPERTY: 'Thêm nhà trọ',
  UPDATE_PROPERTY: 'Sửa cài đặt nhà trọ',
  TRASH_PROPERTY: 'Xoá nhà trọ vào Thùng rác',
  RESTORE_PROPERTY: 'Khôi phục nhà trọ',
  DELETE_PROPERTY: 'Xoá hẳn nhà trọ',
  START_MAINTENANCE: 'Bật bảo trì nhà trọ',
  END_MAINTENANCE: 'Tắt bảo trì nhà trọ',
  CREATE_ROOM: 'Thêm phòng',
  UPDATE_ROOM: 'Sửa phòng',
  DELETE_ROOM: 'Xoá phòng',
  RESTORE_ROOM: 'Khôi phục phòng',
  CREATE_SERVICE_FEE: 'Thêm phí dịch vụ',
  UPDATE_SERVICE_FEE: 'Sửa phí dịch vụ',
  CREATE_TENANT: 'Thêm khách thuê',
  UPDATE_TENANT: 'Sửa khách thuê',
  SAVE_TENANT_DOCUMENT: 'Lưu ảnh CCCD',
  DELETE_TENANT_DOCUMENTS: 'Xoá ảnh CCCD',
  REMOVE_OCCUPANT: 'Bỏ người ở cùng',
  CREATE_LEASE: 'Tạo hợp đồng thuê',
  UPDATE_LEASE: 'Sửa hợp đồng thuê',
  CANCEL_LEASE: 'Xoá hợp đồng thuê',
  MOVE_OUT: 'Trả phòng',
  CANCEL_MOVE_OUT: 'Huỷ trả phòng',
  CREATE_BILL: 'Tạo hoá đơn phòng',
  UPDATE_BILL: 'Sửa khoản cộng, trừ hoá đơn phòng',
  CANCEL_BILL: 'Huỷ hoá đơn phòng',
  ASSIGN_PROPERTY: 'Giao nhà trọ',
  UNASSIGN_PROPERTY: 'Bỏ giao nhà trọ',
}

export function actionLabel(action: string): string {
  return actionLabels[action] ?? action
}

/** Mã các việc có tên chứa chữ tìm, không phân biệt dấu; không tìm gì thì không có mã nào. */
export function actionsMatching(search: string): readonly string[] {
  if (search.trim() === '') {
    return []
  }
  return Object.keys(actionLabels).filter((action) => matchesSearch(search, actionLabel(action)))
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
  /** Chữ khi trường trống, nếu trống có nghĩa riêng (danh mục cha trống là danh mục cấp 1). */
  readonly emptyLabel?: string
  /** Đổi giá trị sang cách viết trên màn, ví dụ tiền 280000 thành 280.000đ (8.5). */
  readonly format?: (text: string) => string
  /** Danh sách (dòng hàng, hoá đơn được trừ) chỉ hiện số phần tử kèm danh từ này, không hiện chi tiết. */
  readonly countNoun?: string
  /** Mã nội bộ (id quỹ, id khách) chủ tiệm không đọc được; không hiện. */
  readonly isHidden?: true
}

const moneyField = (label: string): FieldLabel => ({
  label,
  format: (text) => `${groupThousands(text)}đ`,
})
const hiddenField: FieldLabel = { label: '', isHidden: true }
const yesNo = { true: 'Có', false: 'Không' }
const inUse = { true: 'Đang dùng', false: 'Ngừng dùng' }
const documentStatus = {
  label: 'Trạng thái',
  valueLabels: { ACTIVE: 'Hiệu lực', CANCELLED: 'Đã huỷ' },
}
const cancelReason = { label: 'Lý do huỷ' }

// Tên trường theo bảng bị tác động; trường chưa có chữ thì hiện tên trường
const fieldLabels: Readonly<Record<string, Readonly<Record<string, FieldLabel>>>> = {
  shop_settings: {
    name: { label: 'Tên tiệm' },
    address: { label: 'Địa chỉ' },
    phone: { label: 'Số điện thoại' },
    // Nạp bản sao lưu (mục 11.5)
    importId: hiddenField,
    fileCreatedAt: { label: 'Giờ tạo file', format: formatDateTime },
    addedRows: { label: 'Số bản ghi đã thêm' },
    updatedRows: { label: 'Số bản ghi đã cập nhật' },
    reason: { label: 'Lý do' },
  },
  [usersEntityType]: {
    username: { label: 'Tên đăng nhập' },
    fullName: { label: 'Họ tên' },
    lastName: { label: 'Họ và tên đệm' },
    firstName: { label: 'Tên' },
    role: { label: 'Vai trò', valueLabels: roleLabels },
    status: { label: 'Trạng thái', valueLabels: statusLabels },
    // Đăng nhập, khoá tạm (mục 11.5)
    deviceName: { label: 'Máy', emptyLabel: 'Không rõ' },
    deviceCode: { label: 'Mã máy' },
    lockedUntil: { label: 'Khoá đến', format: formatDateTime },
  },
  // Danh mục (M10); bảng của car-wash nhưng chỉ là tên trường, không import car-wash
  categories: {
    name: { label: 'Tên danh mục' },
    parentId: { label: 'Mã danh mục cha', emptyLabel: 'Không có' },
    parentName: { label: 'Danh mục cha', emptyLabel: 'Không có, là danh mục cấp 1' },
    isHidden: { label: 'Trạng thái', valueLabels: { true: 'Đã ẩn', false: 'Đang hiện' } },
    sortOrder: { label: 'Thứ tự' },
  },
  // Hàng hoá (M11)
  products: {
    code: { label: 'Mã' },
    name: { label: 'Tên hàng hoá' },
    categoryId: { label: 'Mã danh mục' },
    categoryName: { label: 'Danh mục' },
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
    isStockTracked: { label: 'Theo dõi kho', valueLabels: yesNo },
  },
  // Quỹ, hình thức thanh toán, phiếu quỹ (M13, M14, M20)
  funds: {
    name: { label: 'Tên' },
    bankName: { label: 'Ngân hàng', emptyLabel: 'Không có' },
    accountNumber: { label: 'Số tài khoản', emptyLabel: 'Không có' },
    isDefault: { label: 'Mặc định', valueLabels: yesNo },
    isActive: { label: 'Trạng thái', valueLabels: inUse },
    openingBalance: moneyField('Số dư ban đầu'),
    startDate: { label: 'Từ ngày', format: formatDate },
  },
  payment_methods: {
    name: { label: 'Tên' },
    kind: { label: 'Loại', valueLabels: { CASH: 'Tiền mặt', BANK_TRANSFER: 'Chuyển khoản' } },
    defaultFundId: hiddenField,
    isActive: { label: 'Trạng thái', valueLabels: inUse },
  },
  expense_types: {
    name: { label: 'Tên' },
    isActive: { label: 'Trạng thái', valueLabels: inUse },
  },
  fund_entries: {
    code: { label: 'Mã phiếu' },
    kind: {
      label: 'Loại phiếu',
      valueLabels: {
        OTHER_IN: 'Thu khác',
        OTHER_OUT: 'Phiếu chi',
        FUND_TRANSFER: 'Chuyển quỹ',
        EXPENSE: 'Chi phí',
        DEPOSIT_IN: 'Nhận cọc',
        DEPOSIT_OUT: 'Trả cọc',
        RENT_IN: 'Thu tiền phòng',
        RENT_OUT: 'Trả lại tiền phòng',
      },
    },
    amount: moneyField('Số tiền'),
    fundName: { label: 'Quỹ' },
    fundId: hiddenField,
    toFundId: hiddenField,
    expenseType: { label: 'Loại chi', emptyLabel: 'Không có' },
    description: { label: 'Lý do' },
    occurredAt: { label: 'Lúc', format: formatDateTime },
    status: documentStatus,
    cancelReason,
  },
  // Khách hàng, thu nợ (M21, M22)
  customers: {
    name: { label: 'Tên khách' },
    phone: { label: 'Số điện thoại', emptyLabel: 'Không có' },
    licensePlate: { label: 'Biển số', emptyLabel: 'Không có' },
    canOweDebt: { label: 'Cho nợ', valueLabels: yesNo },
    isActive: { label: 'Trạng thái', valueLabels: inUse },
  },
  debt_receipts: {
    code: { label: 'Mã phiếu' },
    customerId: hiddenField,
    amount: moneyField('Số tiền thu'),
    fundId: hiddenField,
    allocationMode: {
      label: 'Cách trừ',
      valueLabels: { OLDEST_FIRST: 'Hoá đơn cũ trước', SINGLE_INVOICE: 'Một hoá đơn' },
    },
    allocations: { label: 'Trừ vào', countNoun: 'hoá đơn' },
    status: documentStatus,
    cancelReason,
  },
  // Đơn hàng, đơn chờ xử lý (M04, M06, M09, M25)
  orders: {
    orderCode: { label: 'Mã đơn' },
    invoiceCode: { label: 'Mã hoá đơn' },
    status: {
      label: 'Trạng thái',
      valueLabels: { DRAFT: 'Lưu tạm', COMPLETED: 'Đã thanh toán', CANCELLED: 'Đã huỷ' },
    },
    cancelReason,
    refundAmount: moneyField('Hoàn tiền'),
    newOrderId: hiddenField,
    newOrderCode: { label: 'Đơn tạo lại' },
    customerId: hiddenField,
    debtAmount: moneyField('Số nợ'),
    priceDifferences: { label: 'Hàng khác giá hiện tại', countNoun: 'hàng' },
  },
  pending_orders: {
    invoiceCode: { label: 'Mã hoá đơn' },
    temporaryCode: { label: 'Mã tạm' },
    amountKept: moneyField('Tiền đã thu'),
    serverAmountDue: moneyField('Máy chủ tính'),
    amountDue: moneyField('Phải trả'),
    note: { label: 'Ghi chú', emptyLabel: 'Không có' },
  },
  // Phiếu kho (M24)
  stock_documents: {
    code: { label: 'Mã phiếu' },
    kind: {
      label: 'Loại phiếu',
      valueLabels: { PURCHASE: 'Nhập hàng', STOCKTAKE: 'Kiểm kho', OPENING: 'Tồn ban đầu' },
    },
    totalAmount: moneyField('Tổng tiền'),
    fundId: hiddenField,
    lines: { label: 'Hàng', countNoun: 'dòng hàng' },
    status: documentStatus,
    cancelReason,
  },
  // Khu, phòng, phí dịch vụ (PM04, PM05); bảng của rental nhưng chỉ là tên trường, không import rental
  properties: {
    id: hiddenField,
    code: { label: 'Mã ngắn' },
    name: { label: 'Tên nhà trọ' },
    address: { label: 'Địa chỉ', emptyLabel: 'Không có' },
    electricityPrice: moneyField('Giá điện'),
    waterPricing: {
      label: 'Cách tính nước',
      valueLabels: {
        PER_CUBIC_METER: 'Theo khối',
        PER_PERSON: 'Theo người',
        PER_ROOM: 'Khoán theo phòng',
      },
    },
    waterPrice: moneyField('Giá nước'),
    billingDay: { label: 'Ngày làm hoá đơn', emptyLabel: 'Ngày cuối tháng' },
    underMaintenanceSince: hiddenField,
    reason: { label: 'Lý do' },
  },
  rooms: {
    id: hiddenField,
    code: { label: 'Mã phòng' },
    rent: moneyField('Giá thuê'),
    floorOrWing: { label: 'Tầng hoặc dãy' },
    maxOccupants: { label: 'Số người tối đa' },
    status: {
      label: 'Trạng thái',
      valueLabels: { VACANT: 'Trống', OCCUPIED: 'Đang thuê', UNDER_REPAIR: 'Đang sửa' },
    },
  },
  // Khách thuê, hợp đồng (PM06, PM07); máy chủ không ghi số CCCD vào nhật ký (mục 17.8)
  tenants: {
    fullName: { label: 'Họ tên' },
    phone: { label: 'Số điện thoại', emptyLabel: 'Không có' },
    birthDate: { label: 'Ngày sinh', emptyLabel: 'Không có', format: formatDate },
    isIdNumberChanged: { label: 'Đã đổi số CCCD', valueLabels: yesNo },
    side: { label: 'Mặt', valueLabels: { FRONT: 'Mặt trước', BACK: 'Mặt sau' } },
    roomCode: { label: 'Phòng', emptyLabel: 'Chưa ở phòng nào' },
  },
  leases: {
    roomCode: { label: 'Phòng' },
    tenantName: { label: 'Khách chính' },
    startDate: { label: 'Ngày vào', format: formatDate },
    endDate: { label: 'Hết hạn', emptyLabel: 'Không ghi', format: formatDate },
    rent: moneyField('Giá thuê'),
    depositAmount: moneyField('Tiền cọc'),
    occupantCount: { label: 'Số người' },
    vehicleCount: { label: 'Số xe' },
    serviceFees: { label: 'Phí dịch vụ', emptyLabel: 'Không có' },
    electricityReading: { label: 'Điện lúc vào', format: formatDecimal },
    waterReading: { label: 'Nước lúc vào', emptyLabel: 'Không có', format: formatDecimal },
    status: {
      label: 'Trạng thái',
      valueLabels: { ACTIVE: 'Đang thuê', ENDED: 'Đã trả phòng', CANCELLED: 'Đã xoá' },
    },
    depositCancelled: moneyField('Tiền cọc đã huỷ phiếu'),
    moveOutDate: { label: 'Ngày trả', emptyLabel: 'Chưa trả', format: formatDate },
    finalElectricityReading: { label: 'Điện lúc trả', format: formatDecimal },
    finalWaterReading: { label: 'Nước lúc trả', emptyLabel: 'Không chốt', format: formatDecimal },
    billCode: { label: 'Hoá đơn cuối' },
    replacedBillCode: { label: 'Thay hoá đơn', emptyLabel: 'Không có' },
    totalAmount: moneyField('Tổng hoá đơn cuối'),
    depositDeducted: moneyField('Trừ cọc'),
    refundAmount: moneyField('Trả lại khách'),
    rentRefund: moneyField('Trong đó tiền phòng thu dư'),
    remainingDebt: moneyField('Khách còn nợ'),
    cancelReason,
  },
  bills: {
    code: { label: 'Mã hoá đơn' },
    roomCode: { label: 'Phòng' },
    period: { label: 'Tháng' },
    electricityReading: { label: 'Số điện', format: formatDecimal },
    waterReading: { label: 'Số nước', emptyLabel: 'Không chốt', format: formatDecimal },
    totalAmount: moneyField('Tổng tiền'),
    adjustments: { label: 'Khoản cộng, trừ', emptyLabel: 'Không có' },
    status: documentStatus,
    cancelReason,
  },
  trash_entries: {
    kind: { label: 'Loại mục', valueLabels: trashKindLabels },
    name: { label: 'Tên' },
    revenueChange: { ...moneyField('Doanh thu đổi'), emptyLabel: 'Không đổi' },
    fundChange: { ...moneyField('Quỹ đổi'), emptyLabel: 'Không đổi' },
    debtChange: { ...moneyField('Nợ đổi'), emptyLabel: 'Không đổi' },
    deletedAt: { label: 'Xoá lúc', format: formatDateTime },
  },
  service_fees: {
    id: hiddenField,
    name: { label: 'Tên phí' },
    basis: {
      label: 'Tính theo',
      valueLabels: { PER_ROOM: 'Phòng', PER_PERSON: 'Người', PER_VEHICLE: 'Xe' },
    },
    unitPrice: moneyField('Đơn giá'),
    isActive: { label: 'Trạng thái', valueLabels: inUse },
  },
}

export function isShownField(entityType: string, field: string): boolean {
  return fieldLabels[entityType]?.[field]?.isHidden !== true
}

const emptyValueLabel = '(trống)'

export function fieldLabel(entityType: string, field: string): string {
  return fieldLabels[entityType]?.[field]?.label ?? field
}

export function valueLabel(entityType: string, field: string, value: unknown): string {
  if (value === null || value === undefined || value === '') {
    return fieldLabels[entityType]?.[field]?.emptyLabel ?? emptyValueLabel
  }
  const labels = fieldLabels[entityType]?.[field]
  if (Array.isArray(value) && labels?.countNoun !== undefined) {
    return `${String(value.length)} ${labels.countNoun}`
  }
  const text = typeof value === 'string' ? value : JSON.stringify(value)
  return labels?.valueLabels?.[text] ?? labels?.format?.(text) ?? text
}
