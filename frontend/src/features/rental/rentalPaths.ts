/** Đường dẫn phòng trọ. Id khu luôn nằm trên đường dẫn, để tải lại trang vẫn đúng khu (mục 17.2). */
export const rentalPath = '/rental'

export const rentalPaths = {
  more: `${rentalPath}/more`,
  admin: `${rentalPath}/admin`,
  newProperty: `${rentalPath}/admin/properties/new`,
  managers: `${rentalPath}/admin/managers`,
  newManager: `${rentalPath}/admin/managers/new`,
  manager: (userId: number) => `${rentalPath}/admin/managers/${String(userId)}`,
  assignOwner: `${rentalPath}/admin/managers/assign-owner`,
  adminLogs: `${rentalPath}/admin/audit-logs`,
  rooms: (propertyId: number) => `${propertyRoot(propertyId)}/rooms`,
  /** Chi tiết phòng (PM03); các trang sửa phòng, hợp đồng, khách nằm dưới đường dẫn này. */
  room: (propertyId: number, roomId: number) =>
    `${propertyRoot(propertyId)}/rooms/${String(roomId)}`,
  tenant: (propertyId: number, roomId: number, tenantId: number) =>
    `${propertyRoot(propertyId)}/rooms/${String(roomId)}/tenants/${String(tenantId)}`,
  /** Sổ quỹ khu (PM12). */
  cashbook: (propertyId: number) => `${propertyRoot(propertyId)}/cashbook`,
  newFundEntry: (propertyId: number) => `${propertyRoot(propertyId)}/cashbook/new`,
  fundEntry: (propertyId: number, fundEntryId: number) =>
    `${propertyRoot(propertyId)}/cashbook/${String(fundEntryId)}`,
  /** Quản trị khu (PM16). */
  propertySettings: (propertyId: number) => `${propertyRoot(propertyId)}/settings`,
  funds: (propertyId: number) => `${propertyRoot(propertyId)}/settings/funds`,
  propertyLogs: (propertyId: number) => `${propertyRoot(propertyId)}/settings/audit-logs`,
} as const

/** Mẫu để đọc khu đang mở từ đường dẫn. */
export const propertyPathPattern = `${rentalPath}/properties/:propertyId/*`

function propertyRoot(propertyId: number): string {
  return `${rentalPath}/properties/${String(propertyId)}`
}
