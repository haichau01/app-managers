/** Đường dẫn phòng trọ. Id khu luôn nằm trên đường dẫn, để tải lại trang vẫn đúng khu (mục 17.2). */
export const rentalPath = '/rental'

/** Phòng làm mẫu khi nhân đôi. */
export const sourceRoomParam = 'from'

export const rentalPaths = {
  more: `${rentalPath}/more`,
  admin: `${rentalPath}/admin`,
  newProperty: `${rentalPath}/admin/properties/new`,
  managers: `${rentalPath}/admin/managers`,
  newManager: `${rentalPath}/admin/managers/new`,
  manager: (userId: number) => `${rentalPath}/admin/managers/${String(userId)}`,
  assignOwner: `${rentalPath}/admin/managers/assign-owner`,
  adminLogs: `${rentalPath}/admin/audit-logs`,
  trash: `${rentalPath}/admin/trash`,
  /** Báo cáo mọi khu (PM13), chỉ cấp cao nhất. */
  allReports: (period: string) => `${rentalPath}/admin/report?period=${period}`,
  /** Tổng quan khu (PM01). */
  overview: (propertyId: number) => `${propertyRoot(propertyId)}/overview`,
  /** Báo cáo tháng của khu (PM13). Không ghi tháng thì là tháng này. */
  report: (propertyId: number, period?: string) =>
    `${propertyRoot(propertyId)}/report${period === undefined ? '' : `?period=${period}`}`,
  rooms: (propertyId: number) => `${propertyRoot(propertyId)}/rooms`,
  duplicateRoom: (propertyId: number, sourceRoomId: number) =>
    `${propertyRoot(propertyId)}/rooms/new?${sourceRoomParam}=${String(sourceRoomId)}`,
  /** Chi tiết phòng (PM03); các trang sửa phòng, hợp đồng, khách nằm dưới đường dẫn này. */
  room: (propertyId: number, roomId: number) =>
    `${propertyRoot(propertyId)}/rooms/${String(roomId)}`,
  tenant: (propertyId: number, roomId: number, tenantId: number) =>
    `${propertyRoot(propertyId)}/rooms/${String(roomId)}/tenants/${String(tenantId)}`,
  /** Chốt chỉ số (PM08). Không ghi tháng thì là tháng này. */
  meterSheet: (propertyId: number, period?: string) =>
    `${propertyRoot(propertyId)}/meter-readings${period === undefined ? '' : `/${period}`}`,
  /** Hoá đơn tháng (PM09). */
  bills: (propertyId: number, period?: string) =>
    `${propertyRoot(propertyId)}/bills${period === undefined ? '' : `?period=${period}`}`,
  /** Chi tiết hoá đơn (PM10). */
  bill: (propertyId: number, billId: number) =>
    `${propertyRoot(propertyId)}/bills/${String(billId)}`,
  /** Sổ quỹ khu (PM12). */
  cashbook: (propertyId: number) => `${propertyRoot(propertyId)}/cashbook`,
  newFundEntry: (propertyId: number) => `${propertyRoot(propertyId)}/cashbook/new`,
  fundEntry: (propertyId: number, fundEntryId: number) =>
    `${propertyRoot(propertyId)}/cashbook/${String(fundEntryId)}`,
  /** Quản trị khu (PM16). */
  propertySettings: (propertyId: number) => `${propertyRoot(propertyId)}/settings`,
  funds: (propertyId: number) => `${propertyRoot(propertyId)}/settings/funds`,
  formerTenants: (propertyId: number) => `${propertyRoot(propertyId)}/settings/former-tenants`,
  propertyTrash: (propertyId: number) => `${propertyRoot(propertyId)}/settings/trash`,
  propertyLogs: (propertyId: number) => `${propertyRoot(propertyId)}/settings/audit-logs`,
} as const

/** Mẫu để đọc khu đang mở từ đường dẫn. */
export const propertyPathPattern = `${rentalPath}/properties/:propertyId/*`

function propertyRoot(propertyId: number): string {
  return `${rentalPath}/properties/${String(propertyId)}`
}
