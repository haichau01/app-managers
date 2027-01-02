import type { TrashKind } from './trashApi'

/** Tên loại mục ở Thùng rác và nhật ký. */
export const trashKindLabels: Record<TrashKind, string> = {
  INVOICE: 'Hoá đơn',
  DRAFT_ORDER: 'Đơn lưu tạm',
  CUSTOMER: 'Khách hàng',
  DEBT_RECEIPT: 'Phiếu thu nợ',
  FUND_ENTRY: 'Phiếu quỹ',
  STOCK_DOCUMENT: 'Phiếu kho',
  PRODUCT: 'Hàng hoá',
  CATEGORY: 'Danh mục',
  FUND: 'Tài khoản',
  PAYMENT_METHOD: 'Hình thức thanh toán',
  EXPENSE_TYPE: 'Loại chi',
  ROOM: 'Phòng',
  TENANT: 'Khách thuê',
  BILL: 'Hoá đơn phòng',
  SERVICE_FEE: 'Phí dịch vụ',
}
