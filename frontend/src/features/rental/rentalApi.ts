import { httpClient, type DownloadedFile } from '../../shared/api/httpClient'
import { setPageParams, type PageRequest } from '../../shared/usePagedList'
import {
  auditLogPath,
  type AuditLogEntry,
  type AuditLogFilter,
  type AuditLogPage,
} from '../settings/audit-logs/auditLogsApi'
import type { UserStatus } from '../settings/users/usersApi'

export type WaterPricing = 'PER_CUBIC_METER' | 'PER_PERSON' | 'PER_ROOM'
export type RoomStatus = 'VACANT' | 'OCCUPIED' | 'UNDER_REPAIR'
export type ServiceFeeBasis = 'PER_ROOM' | 'PER_PERSON' | 'PER_VEHICLE'

/** Khu người đang đăng nhập vào được. */
export interface PropertyChoice {
  readonly id: number
  readonly code: string
  readonly name: string
  /** Lúc bật bảo trì; null là không bảo trì (mục 17.2). */
  readonly underMaintenanceSince: string | null
}

/** `GET /api/rental/access`: không có khu nào và không phải cấp cao nhất là không vào được phòng trọ. */
export interface RentalAccess {
  readonly isSuperAdmin: boolean
  readonly properties: readonly PropertyChoice[]
}

export interface PropertySettings {
  readonly name: string
  readonly address: string | null
  readonly electricityPrice: number
  readonly waterPricing: WaterPricing
  readonly waterPrice: number
  /** null là ngày cuối tháng. */
  readonly billingDay: number | null
}

export interface Property extends PropertySettings {
  readonly id: number
  readonly code: string
}

export interface NewProperty extends PropertySettings {
  readonly code: string
}

export interface Room {
  readonly id: number
  readonly code: string
  readonly floorOrWing: string | null
  readonly rent: number
  readonly maxOccupants: number
  readonly status: RoomStatus
}

/** Hợp đồng đang hiệu lực, phần đủ cho danh sách phòng (PM02). */
export interface RoomLeaseSummary {
  readonly mainTenantName: string
  readonly occupantCount: number
  readonly vehicleCount: number
  readonly startDate: string
  /** Còn nợ của mọi hoá đơn (PF06). */
  readonly debtAmount: number
}

/** Doanh thu theo khoản; `other` là khoản cộng trừ khoản trừ, có thể âm. */
export interface RevenueBreakdown {
  readonly rent: number
  readonly electricity: number
  readonly water: number
  readonly service: number
  readonly other: number
  readonly total: number
}

/** Số của một khu trong một tháng (PM13). */
export interface PropertyReport {
  readonly propertyId: number
  readonly propertyCode: string
  readonly propertyName: string
  readonly revenue: RevenueBreakdown
  readonly billCount: number
  /** Tiền phòng đã thu và phần trừ cọc, theo ngày thu trong tháng. */
  readonly receivedAmount: number
  /** Còn nợ tới lúc xem của các hoá đơn kỳ này. */
  readonly debtAmount: number
  readonly expenseAmount: number
  /** Cọc đang giữ lúc xem, không theo tháng. */
  readonly depositHeld: number
  readonly profit: number
}

export interface AllPropertiesReport {
  readonly period: string
  readonly properties: readonly PropertyReport[]
}

/** Tổng quan khu trong tháng này và việc cần làm (PM01). */
export interface PropertyOverview {
  readonly period: string
  readonly report: PropertyReport
  readonly occupiedRoomCount: number
  /** Không tính phòng đang sửa. */
  readonly rentableRoomCount: number
  readonly fundBalance: number
  readonly unreadRoomCount: number
  /** null là ngày cuối tháng. */
  readonly billingDay: number | null
  /** Phòng có hoá đơn còn nợ ở bất kỳ tháng nào, cả nợ của khách đã trả phòng. */
  readonly indebtedRooms: readonly {
    readonly roomId: number
    readonly roomCode: string
    readonly debtAmount: number
  }[]
  readonly vacantRooms: readonly { readonly roomId: number; readonly roomCode: string }[]
}

export interface RoomListItem extends Room {
  readonly lease: RoomLeaseSummary | null
}

export interface RoomDetail extends Room {
  readonly currentLease: Lease | null
  /** Các lần thuê đã trả phòng, mới nhất trước. */
  readonly pastLeases: readonly PastLease[]
  /** Từng có hợp đồng, kể cả hợp đồng đã xoá: chỉ xoá mềm được (PF24). */
  readonly hasLeases: boolean
}

export interface PastLease {
  readonly id: number
  readonly mainTenantName: string
  readonly startDate: string
  readonly moveOutDate: string
  readonly finalBillId: number
  readonly debtAmount: number
  /** Khác 0 khi phiếu chi Trả cọc đã bị huỷ. */
  readonly depositHeld: number
}

/** Khách trong danh sách: chỉ biết đã có số, ảnh CCCD chưa, không có số (mục 17.8). */
export interface TenantSummary {
  readonly id: number
  readonly fullName: string
  readonly phone: string | null
  readonly hasIdNumber: boolean
  readonly hasFrontPhoto: boolean
  readonly hasBackPhoto: boolean
  /** null khi không ở phòng nào. */
  readonly currentRoomCode: string | null
}

export interface TenantDetail {
  readonly id: number
  readonly fullName: string
  readonly phone: string | null
  readonly birthDate: string | null
  readonly idNumber: string | null
  /** null khi chưa có ảnh. */
  readonly frontPhotoUpdatedAt: string | null
  readonly backPhotoUpdatedAt: string | null
}

export interface TenantInput {
  readonly fullName: string
  readonly phone: string | null
  readonly birthDate: string | null
  readonly idNumber: string | null
}

export type DocumentSide = 'FRONT' | 'BACK'

export interface LeaseInput {
  readonly startDate: string
  readonly rent: number
  readonly depositAmount: number
  readonly occupantCount: number
  readonly vehicleCount: number
  readonly serviceFeeIds: readonly number[]
  /** Chỉ số lúc vào; số lẻ đi dạng chuỗi. */
  readonly electricityReading: string
  /** null khi khu không tính nước theo khối. */
  readonly waterReading: string | null
}

export interface NewLease extends LeaseInput {
  readonly idempotencyKey: string
  /** Khách đã có; null thì máy chủ tạo khách mới theo `mainTenantName`. */
  readonly mainTenantId: number | null
  readonly mainTenantName: string | null
  /** Số cọc nhận lúc này, có thể ít hơn `depositAmount`. */
  readonly depositReceived: number
  /** null khi chưa nhận cọc. */
  readonly depositFundId: number | null
  /** Giờ nhận cọc; null là bây giờ. */
  readonly depositOccurredAt: string | null
}

export interface Lease {
  readonly id: number
  readonly mainTenant: TenantSummary
  readonly coOccupants: readonly TenantSummary[]
  readonly startDate: string
  readonly rent: number
  readonly depositAmount: number
  /** Thấp hơn `depositAmount` khi phiếu nhận cọc đã huỷ. */
  readonly depositHeld: number
  readonly occupantCount: number
  readonly vehicleCount: number
  readonly serviceFees: readonly { readonly id: number; readonly name: string }[]
  /** Chỉ số lúc vào, sửa được cùng hợp đồng khi chưa có hoá đơn. */
  readonly moveInReading: ReadingNumbers
  readonly latestReading: ReadingNumbers & {
    /** Tiêu thụ so với lần chốt trước; null khi là lần chốt lúc nhận phòng. */
    readonly electricityUsage: string | null
    readonly waterUsage: string | null
  }
  /** Còn nợ của mọi hoá đơn, cả hoá đơn cũ không có trong `bills`. */
  readonly debtAmount: number
  /** Hoá đơn chưa huỷ, mới nhất trước. Có hoá đơn thì không sửa được ngày vào, chỉ số lúc vào. */
  readonly bills: readonly LeaseBill[]
}

/** Một lần chốt; số lẻ đi dạng chuỗi. */
export interface ReadingNumbers {
  readonly readOn: string
  readonly electricityReading: string
  /** null khi khu không tính nước theo khối. */
  readonly waterReading: string | null
}

export interface LeaseBill {
  readonly id: number
  readonly code: string
  /** Dạng 2026-12. */
  readonly period: string
  readonly totalAmount: number
  readonly debtAmount: number
}

/** Số của một đồng hồ; `oldMeterFinal`, `newMeterStart` chỉ có khi thay đồng hồ trong kỳ. */
export interface MeterNumbers {
  readonly reading: string
  readonly oldMeterFinal: string | null
  readonly newMeterStart: string | null
}

/** Một phòng đang thuê trong bảng chốt chỉ số (PM08). */
export interface MeterSheetRow {
  readonly leaseId: number
  readonly roomId: number
  readonly roomCode: string
  readonly mainTenantName: string
  readonly previous: ReadingNumbers
  /** null khi kỳ này chưa chốt. */
  readonly current: {
    readonly electricity: MeterNumbers
    readonly water: MeterNumbers | null
  } | null
  /** Hoá đơn chưa huỷ của kỳ; null khi chưa có. */
  readonly billId: number | null
  /** Không đổi số được: đã có hoá đơn, hoặc đã chốt kỳ sau. */
  readonly isLocked: boolean
}

export interface MeterSheet {
  readonly period: string
  readonly electricityPrice: number
  readonly waterPricing: WaterPricing
  readonly waterPrice: number
  readonly rows: readonly MeterSheetRow[]
}

export interface LeaseReadingInput {
  readonly leaseId: number
  readonly electricity: MeterNumbers
  /** null khi khu không tính nước theo khối. */
  readonly water: MeterNumbers | null
}

/** Hoá đơn máy chủ tính thử, chưa ghi gì. */
export interface BillPreview {
  readonly leaseId: number
  readonly roomCode: string
  readonly lines: readonly BillLine[]
  readonly totalAmount: number
}

export interface BillListItem {
  readonly id: number
  readonly code: string
  readonly roomCode: string
  readonly mainTenantName: string
  readonly totalAmount: number
  readonly paidAmount: number
  /** 0 khi đã huỷ. */
  readonly debtAmount: number
  readonly status: 'ACTIVE' | 'CANCELLED'
  readonly createdAt: string
}

export type BillAdjustmentKind = 'ADDITION' | 'DEDUCTION'

export interface BillLine {
  readonly kind: 'RENT' | 'ELECTRICITY' | 'WATER' | 'SERVICE' | BillAdjustmentKind
  readonly description: string
  /** Ba ô này trống với khoản cộng, khoản trừ. */
  readonly quantity: string | null
  readonly unit: 'DAY' | 'KILOWATT_HOUR' | 'CUBIC_METER' | 'PERSON' | 'VEHICLE' | 'ROOM' | null
  readonly unitPrice: number | null
  /** Luôn không âm, kể cả khoản trừ. */
  readonly lineAmount: number
  /** Bốn số của đồng hồ, chỉ có ở dòng điện và nước theo khối. */
  readonly previousReading: string | null
  readonly currentReading: string | null
  readonly oldMeterFinal: string | null
  readonly newMeterStart: string | null
}

export interface BillDetail extends BillListItem {
  readonly leaseId: number
  /** Hoá đơn cuối lúc trả phòng: chỉ huỷ cùng lần trả phòng. */
  readonly isFinal: boolean
  /** Khách đã trả phòng: không huỷ hoá đơn nào của hợp đồng. */
  readonly isLeaseEnded: boolean
  /** Phần trừ cọc, đã nằm trong `paidAmount`. */
  readonly depositDeducted: number
  /** Nợ các tháng trước, không cộng vào tổng (17.5 quy tắc 13). */
  readonly previousDebt: number
  /** Tổng còn nợ của hợp đồng: số tiền tối đa của một lần thu. */
  readonly leaseDebt: number
  readonly period: string
  readonly roomId: number
  readonly lines: readonly BillLine[]
  readonly createdByName: string
  readonly cancelReason: string | null
  readonly cancelledByName: string | null
  readonly cancelledAt: string | null
}

export interface BillAdjustmentInput {
  readonly kind: BillAdjustmentKind
  readonly description: string
  readonly amount: number
}

/** Một lần nhận tiền của hợp đồng: nhận cọc, thu tiền phòng. */
export interface LeaseReceipt {
  readonly idempotencyKey: string
  readonly amount: number
  readonly fundId: number
  /** null là bây giờ. */
  readonly occurredAt: string | null
}

/** Số cuối và khoản bồi thường lúc trả phòng (PM11). */
export interface MoveOutInput {
  readonly moveOutDate: string
  readonly electricity: MeterNumbers
  /** null khi khu không tính nước theo khối. */
  readonly water: MeterNumbers | null
  readonly adjustments: readonly BillAdjustmentInput[]
}

export interface NewMoveOut extends MoveOutInput {
  readonly idempotencyKey: string
  /** Số tiền trả lại khách đang hiện trên màn; máy chủ từ chối nếu đã khác. */
  readonly refundAmount: number
  /** Khách còn nợ đang hiện trên màn; kiểm tra như `refundAmount`. */
  readonly remainingDebt: number
  /** null khi không trả lại đồng nào. */
  readonly refundFundId: number | null
}

/** Quyết toán máy chủ tính thử, chưa ghi gì. */
export interface MoveOutPreview {
  readonly lines: readonly BillLine[]
  readonly billTotal: number
  /** Đã thu của hoá đơn tháng được hoá đơn cuối thay thế (17.5 quy tắc 17a). */
  readonly billPaid: number
  readonly previousDebt: number
  readonly depositHeld: number
  readonly depositDeducted: number
  /** Tiền phòng đã thu dư, nằm trong `refundAmount`. */
  readonly rentRefund: number
  readonly refundAmount: number
  readonly remainingDebt: number
}

export interface RoomInput {
  readonly code: string
  readonly floorOrWing: string
  readonly rent: number
  readonly maxOccupants: number
  readonly isUnderRepair: boolean
}

export interface ServiceFeeInput {
  readonly name: string
  readonly basis: ServiceFeeBasis
  readonly unitPrice: number
  readonly isActive: boolean
}

export interface ServiceFee extends ServiceFeeInput {
  readonly id: number
}

export interface FundInput {
  readonly name: string
  readonly bankName: string | null
  readonly accountNumber: string | null
  /** Đồng, cho phép âm. */
  readonly openingBalance: number
  /** Ngày tiền trong quỹ đúng bằng số dư ban đầu, dạng 2026-12-01. */
  readonly startDate: string
  readonly isActive: boolean
}

export interface Fund extends FundInput {
  readonly id: number
  readonly kind: 'CASH' | 'BANK_ACCOUNT'
  /** Số dư hiện tại, không tính phiếu huỷ. */
  readonly balance: number
}

/** Các loại phiếu ghi tay. */
export type ManualFundEntryKind = 'OTHER_IN' | 'EXPENSE' | 'FUND_TRANSFER'
export type FundEntryKind =
  ManualFundEntryKind | 'DEPOSIT_IN' | 'DEPOSIT_OUT' | 'RENT_IN' | 'RENT_OUT'
export type FundDirection = 'IN' | 'OUT'

export interface FundEntryFilter {
  readonly from: string
  readonly to: string
  /** Chữ của ô lọc; trống là mọi quỹ, mọi loại. */
  readonly fundId: string
  readonly kind: string
}

export interface FundEntryListItem {
  readonly id: number
  readonly code: string
  readonly kind: FundEntryKind
  readonly direction: FundDirection
  readonly fundName: string
  readonly amount: number
  readonly occurredAt: string
  readonly description: string
  readonly status: 'ACTIVE' | 'CANCELLED'
}

export interface FundEntryPage {
  readonly items: readonly FundEntryListItem[]
  readonly totalCount: number
  readonly page: number
  readonly pageSize: number
}

export interface FundEntryDetail extends FundEntryListItem {
  /** Chuyển quỹ với khu khác: chỉ cấp cao nhất huỷ được. */
  readonly isBetweenProperties: boolean
  /** Bên kia của lần chuyển; null khi là khu khác mà người xem không được thấy (mục 17.2). */
  readonly counterpartFundName: string | null
  readonly counterpartPropertyName: string | null
  readonly counterpartCode: string | null
  readonly createdByName: string
  readonly createdAt: string
  readonly cancelReason: string | null
  readonly cancelledByName: string | null
  readonly cancelledAt: string | null
}

export interface NewFundEntry {
  readonly idempotencyKey: string
  readonly kind: ManualFundEntryKind
  readonly amount: number
  readonly fundId: number
  readonly toFundId: number | null
  readonly description: string | null
  /** null là lúc máy chủ nhận. */
  readonly occurredAt: string | null
}

/** Một dòng danh sách khu ở PM14. */
export interface PropertySummary extends PropertyChoice {
  readonly address: string | null
  readonly roomCount: number
  readonly occupiedRoomCount: number
  readonly managerNames: readonly string[]
}

/** Nhà trọ, phòng và hoá đơn đã xoá còn khôi phục được (PF24–PF26). */
export interface RentalTrash {
  readonly properties: readonly DeletedProperty[]
  readonly rooms: readonly DeletedRoom[]
  readonly bills: readonly DeletedBill[]
}

export interface DeletedBill {
  readonly id: number
  readonly code: string
  readonly roomCode: string
  readonly period: string
  readonly totalAmount: number
  readonly propertyId: number
  readonly propertyName: string
  readonly deletedAt: string
  readonly deletedByName: string
  readonly restorableUntil: string
}

export interface DeletedProperty {
  readonly id: number
  readonly code: string
  readonly name: string
  readonly deletedAt: string
  readonly deletedByName: string
  /** Lúc máy chủ tự xoá hẳn. */
  readonly permanentlyDeletedAt: string
}

export interface DeletedRoom {
  readonly id: number
  readonly code: string
  readonly propertyId: number
  readonly propertyName: string
  readonly deletedAt: string
}

/** Một người được giao khu: quản lý khu, hoặc chủ tiệm. CASHIER là chủ tiệm đã bị đổi vai trò, không còn vào được khu. */
export interface PropertyManager {
  readonly userId: number
  readonly username: string
  readonly lastName: string | null
  readonly firstName: string
  readonly fullName: string
  readonly role: 'PROPERTY_MANAGER' | 'OWNER' | 'CASHIER'
  readonly status: UserStatus
  /** null khi nhà trọ của người này đã bị xoá mà chưa giao nhà trọ khác (PF25). */
  readonly propertyId: number | null
  readonly propertyName: string | null
}

export interface ManagerChanges {
  readonly propertyId: number
  readonly lastName: string | null
  readonly firstName: string
}

export interface NewManager extends ManagerChanges {
  readonly username: string
  readonly password: string
}

export interface AssignableOwner {
  readonly userId: number
  readonly username: string
  readonly fullName: string
}

// Nhật ký phòng trọ luôn do người dùng làm, nên máy chủ không gửi nguồn
type RentalLogEntry = Omit<AuditLogEntry, 'actorType' | 'place'> & { readonly propertyName: string }

interface RentalLogPage {
  readonly items: readonly RentalLogEntry[]
  readonly nextBefore: number | null
}

interface Created {
  readonly id: number
}

const propertyPath = (propertyId: number) => `/api/rental/properties/${String(propertyId)}`
const tenantPath = (propertyId: number, tenantId: number) =>
  `${propertyPath(propertyId)}/tenants/${String(tenantId)}`
const leasePath = (propertyId: number, leaseId: number) =>
  `${propertyPath(propertyId)}/leases/${String(leaseId)}`
const billPath = (propertyId: number, billId: number) =>
  `${propertyPath(propertyId)}/bills/${String(billId)}`
const adminPropertyPath = (propertyId: number) =>
  `/api/rental/admin/properties/${String(propertyId)}`
const managerPath = (userId: number) => `/api/rental/admin/managers/${String(userId)}`
const ownerPropertyPath = (userId: number) => `/api/rental/admin/owners/${String(userId)}/property`

/** API phòng trọ (mục 17). Máy chủ kiểm tra khu ở từng API; khu của người khác trả 404. */
export const rentalApi = {
  getAccess(signal?: AbortSignal): Promise<RentalAccess> {
    return httpClient.get<RentalAccess>('/api/rental/access', signal)
  },

  getProperty(propertyId: number, signal?: AbortSignal): Promise<Property> {
    return httpClient.get<Property>(propertyPath(propertyId), signal)
  },

  async updateProperty(propertyId: number, settings: PropertySettings): Promise<void> {
    await httpClient.put<undefined>(propertyPath(propertyId), settings)
  },

  listRooms(propertyId: number, signal?: AbortSignal): Promise<readonly RoomListItem[]> {
    return httpClient.get<readonly RoomListItem[]>(`${propertyPath(propertyId)}/rooms`, signal)
  },

  getRoom(propertyId: number, roomId: string, signal?: AbortSignal): Promise<RoomDetail> {
    const path = `${propertyPath(propertyId)}/rooms/${encodeURIComponent(roomId)}`
    return httpClient.get<RoomDetail>(path, signal)
  },

  /** @returns Id của phòng mới. */
  async createRoom(propertyId: number, room: RoomInput): Promise<number> {
    const created = await httpClient.post<Created>(`${propertyPath(propertyId)}/rooms`, room)
    return created.id
  },

  /** Chỉ xoá được phòng chưa từng cho thuê. */
  async deleteRoom(propertyId: number, roomId: number): Promise<void> {
    await httpClient.delete<undefined>(`${propertyPath(propertyId)}/rooms/${String(roomId)}`)
  },

  /** Ẩn phòng đã từng cho thuê, giữ hoá đơn cũ (PF24). Chỉ cấp cao nhất và quản trị. */
  async softDeleteRoom(propertyId: number, roomId: number): Promise<void> {
    const path = `${propertyPath(propertyId)}/rooms/${String(roomId)}/soft-delete`
    await httpClient.post<undefined>(path, {})
  },

  async restoreRoom(propertyId: number, roomId: number): Promise<void> {
    const path = `${propertyPath(propertyId)}/rooms/${String(roomId)}/restore`
    await httpClient.post<undefined>(path, {})
  },

  async updateRoom(propertyId: number, roomId: number, room: RoomInput): Promise<void> {
    await httpClient.put<undefined>(`${propertyPath(propertyId)}/rooms/${String(roomId)}`, room)
  },

  listTenants(propertyId: number, signal?: AbortSignal): Promise<readonly TenantSummary[]> {
    return httpClient.get<readonly TenantSummary[]>(`${propertyPath(propertyId)}/tenants`, signal)
  },

  getTenant(propertyId: number, tenantId: string, signal?: AbortSignal): Promise<TenantDetail> {
    const path = `${propertyPath(propertyId)}/tenants/${encodeURIComponent(tenantId)}`
    return httpClient.get<TenantDetail>(path, signal)
  },

  /**
   * @param coOccupantOfLeaseId Thêm luôn làm người ở cùng của hợp đồng này; null là khách chưa có phòng.
   * @param idempotencyKey Gửi lại cùng mã thì máy chủ trả khách đã ghi, không thêm người thứ hai.
   */
  async createTenant(
    propertyId: number,
    tenant: TenantInput,
    coOccupantOfLeaseId: number | null,
    idempotencyKey: string,
  ): Promise<number> {
    const created = await httpClient.post<Created>(`${propertyPath(propertyId)}/tenants`, {
      ...tenant,
      coOccupantOfLeaseId,
      idempotencyKey,
    })
    return created.id
  },

  async updateTenant(propertyId: number, tenantId: number, tenant: TenantInput): Promise<void> {
    await httpClient.put<undefined>(tenantPath(propertyId, tenantId), tenant)
  },

  saveTenantPhoto(
    propertyId: number,
    tenantId: number,
    side: DocumentSide,
    photo: Blob,
  ): Promise<void> {
    return httpClient.putFile(`${tenantPath(propertyId, tenantId)}/documents/${side}`, photo)
  },

  /** Đường dẫn cho thẻ `img`; kèm lúc đổi ảnh để thay ảnh xong thì trình duyệt tải ảnh mới. */
  tenantPhotoUrl(
    propertyId: number,
    tenantId: number,
    side: DocumentSide,
    updatedAt: string,
  ): string {
    return `${tenantPath(propertyId, tenantId)}/documents/${side}?v=${encodeURIComponent(updatedAt)}`
  },

  /** Xoá hẳn ảnh hai mặt; chỉ cấp cao nhất, khách không còn ở phòng nào (mục 17.2). */
  async deleteTenantPhotos(propertyId: number, tenantId: number): Promise<void> {
    const path = `${adminPropertyPath(propertyId)}/tenants/${String(tenantId)}/documents`
    await httpClient.delete<undefined>(path)
  },

  async createLease(propertyId: number, roomId: number, lease: NewLease): Promise<void> {
    const path = `${propertyPath(propertyId)}/rooms/${String(roomId)}/leases`
    await httpClient.post<Created>(path, lease)
  },

  async updateLease(propertyId: number, leaseId: number, lease: LeaseInput): Promise<void> {
    await httpClient.put<undefined>(leasePath(propertyId, leaseId), lease)
  },

  async receiveDeposit(propertyId: number, leaseId: number, deposit: LeaseReceipt): Promise<void> {
    await httpClient.post<Created>(`${leasePath(propertyId, leaseId)}/deposits`, deposit)
  },

  async collectRent(propertyId: number, leaseId: number, receipt: LeaseReceipt): Promise<void> {
    await httpClient.post<Created>(`${leasePath(propertyId, leaseId)}/rent-receipts`, receipt)
  },

  previewMoveOut(
    propertyId: number,
    leaseId: number,
    moveOut: MoveOutInput,
    signal?: AbortSignal,
  ): Promise<MoveOutPreview> {
    const path = `${leasePath(propertyId, leaseId)}/move-out/preview`
    return httpClient.post<MoveOutPreview>(path, moveOut, signal)
  },

  /** Trả về hoá đơn cuối. */
  moveOut(
    propertyId: number,
    leaseId: number,
    moveOut: NewMoveOut,
  ): Promise<{ readonly id: number; readonly code: string }> {
    return httpClient.post(`${leasePath(propertyId, leaseId)}/move-out`, moveOut)
  },

  /** Xoá hợp đồng tạo nhầm: phiếu nhận cọc huỷ cùng lúc (17.5 quy tắc 23a). */
  async cancelLease(propertyId: number, leaseId: number, reason: string): Promise<void> {
    await httpClient.post<undefined>(`${leasePath(propertyId, leaseId)}/cancel`, { reason })
  },

  async cancelMoveOut(propertyId: number, leaseId: number, reason: string): Promise<void> {
    const path = `${leasePath(propertyId, leaseId)}/move-out/cancel`
    await httpClient.post<undefined>(path, { reason })
  },

  /** Người ở cùng không ở phòng nữa; hồ sơ khách vẫn giữ. */
  async removeOccupant(propertyId: number, leaseId: number, tenantId: number): Promise<void> {
    const path = `${leasePath(propertyId, leaseId)}/occupants/${String(tenantId)}`
    await httpClient.delete<undefined>(path)
  },

  getMeterSheet(propertyId: number, period: string, signal?: AbortSignal): Promise<MeterSheet> {
    return httpClient.get<MeterSheet>(
      `${propertyPath(propertyId)}/meter-sheet?period=${period}`,
      signal,
    )
  },

  /** Lưu chỉ số và tạo hoá đơn cho đúng các hợp đồng gửi lên; gửi lại cùng số thì không tạo thêm. */
  createBills(
    propertyId: number,
    period: string,
    readings: readonly LeaseReadingInput[],
  ): Promise<readonly { readonly id: number; readonly code: string }[]> {
    return httpClient.post(`${propertyPath(propertyId)}/bills`, { period, readings })
  },

  previewBills(
    propertyId: number,
    period: string,
    readings: readonly LeaseReadingInput[],
  ): Promise<readonly BillPreview[]> {
    return httpClient.post(`${propertyPath(propertyId)}/bills/preview`, { period, readings })
  },

  listBills(
    propertyId: number,
    period: string,
    signal?: AbortSignal,
  ): Promise<readonly BillListItem[]> {
    return httpClient.get<readonly BillListItem[]>(
      `${propertyPath(propertyId)}/bills?period=${period}`,
      signal,
    )
  },

  getBill(propertyId: number, billId: string, signal?: AbortSignal): Promise<BillDetail> {
    const path = `${propertyPath(propertyId)}/bills/${encodeURIComponent(billId)}`
    return httpClient.get<BillDetail>(path, signal)
  },

  /**
   * @param totalAmount Tổng hoá đơn đang hiện trên màn; máy chủ từ chối nếu đã khác.
   * @param adjustments Toàn bộ khoản cộng, khoản trừ; khoản không có trong danh sách thì bị bỏ.
   */
  async setBillAdjustments(
    propertyId: number,
    billId: number,
    totalAmount: number,
    adjustments: readonly BillAdjustmentInput[],
  ): Promise<void> {
    await httpClient.put<undefined>(`${billPath(propertyId, billId)}/adjustments`, {
      totalAmount,
      adjustments,
    })
  },

  async cancelBill(propertyId: number, billId: number, reason: string): Promise<void> {
    await httpClient.post<undefined>(`${billPath(propertyId, billId)}/cancel`, { reason })
  },

  /** Chuyển hoá đơn cùng phiếu thu của nó vào Thùng rác (PF26). Chỉ cấp cao nhất và quản trị. */
  async deleteBill(propertyId: number, billId: number, confirmedCode: string): Promise<void> {
    await httpClient.delete<undefined>(
      `${billPath(propertyId, billId)}?confirmedCode=${encodeURIComponent(confirmedCode)}`,
    )
  },

  async restoreBill(propertyId: number, billId: number): Promise<void> {
    await httpClient.post<undefined>(`${billPath(propertyId, billId)}/restore`, {})
  },

  getOverview(propertyId: number, signal?: AbortSignal): Promise<PropertyOverview> {
    return httpClient.get<PropertyOverview>(`${propertyPath(propertyId)}/overview`, signal)
  },

  getReport(propertyId: number, period: string, signal?: AbortSignal): Promise<PropertyReport> {
    return httpClient.get<PropertyReport>(
      `${propertyPath(propertyId)}/report?period=${period}`,
      signal,
    )
  },

  /** File Excel của báo cáo đang xem (PF23). */
  exportReport(propertyId: number, period: string): Promise<DownloadedFile> {
    return httpClient.getFile(`${propertyPath(propertyId)}/report/excel?period=${period}`)
  },

  listServiceFees(propertyId: number, signal?: AbortSignal): Promise<readonly ServiceFee[]> {
    return httpClient.get<readonly ServiceFee[]>(`${propertyPath(propertyId)}/service-fees`, signal)
  },

  async createServiceFee(propertyId: number, fee: ServiceFeeInput): Promise<void> {
    await httpClient.post<Created>(`${propertyPath(propertyId)}/service-fees`, fee)
  },

  async updateServiceFee(propertyId: number, feeId: number, fee: ServiceFeeInput): Promise<void> {
    await httpClient.put<undefined>(
      `${propertyPath(propertyId)}/service-fees/${String(feeId)}`,
      fee,
    )
  },

  listFunds(propertyId: number, signal?: AbortSignal): Promise<readonly Fund[]> {
    return httpClient.get<readonly Fund[]>(`${propertyPath(propertyId)}/funds`, signal)
  },

  async createBankAccount(propertyId: number, fund: FundInput): Promise<void> {
    await httpClient.post<Created>(`${propertyPath(propertyId)}/funds`, fund)
  },

  async updateFund(propertyId: number, fundId: number, fund: FundInput): Promise<void> {
    await httpClient.put<undefined>(`${propertyPath(propertyId)}/funds/${String(fundId)}`, fund)
  },

  listFundEntries(
    propertyId: number,
    filter: FundEntryFilter,
    page: PageRequest,
    signal?: AbortSignal,
  ): Promise<FundEntryPage> {
    const query = new URLSearchParams({ from: filter.from, to: filter.to })
    if (filter.fundId !== '') {
      query.set('fundId', filter.fundId)
    }
    if (filter.kind !== '') {
      query.set('kind', filter.kind)
    }
    setPageParams(query, page)
    const path = `${propertyPath(propertyId)}/fund-entries?${query.toString()}`
    return httpClient.get<FundEntryPage>(path, signal)
  },

  getFundEntry(
    propertyId: number,
    fundEntryId: string,
    signal?: AbortSignal,
  ): Promise<FundEntryDetail> {
    const path = `${propertyPath(propertyId)}/fund-entries/${encodeURIComponent(fundEntryId)}`
    return httpClient.get<FundEntryDetail>(path, signal)
  },

  createFundEntry(
    propertyId: number,
    entry: NewFundEntry,
  ): Promise<{ readonly id: number; readonly code: string }> {
    return httpClient.post(`${propertyPath(propertyId)}/fund-entries`, entry)
  },

  async cancelFundEntry(propertyId: number, fundEntryId: number, reason: string): Promise<void> {
    await httpClient.post<undefined>(
      `${propertyPath(propertyId)}/fund-entries/${String(fundEntryId)}/cancel`,
      { reason },
    )
  },

  listPropertyLogs(
    propertyId: number,
    filter: AuditLogFilter,
    before: number | null,
    signal?: AbortSignal,
  ): Promise<AuditLogPage> {
    return getLogs(auditLogPath(`${propertyPath(propertyId)}/audit-logs`, filter, before), signal)
  },

  // Quản trị phòng trọ (PM14): chỉ cấp cao nhất

  getAllPropertiesReport(period: string, signal?: AbortSignal): Promise<AllPropertiesReport> {
    return httpClient.get<AllPropertiesReport>(`/api/rental/admin/report?period=${period}`, signal)
  },

  exportAllPropertiesReport(period: string): Promise<DownloadedFile> {
    return httpClient.getFile(`/api/rental/admin/report/excel?period=${period}`)
  },

  listProperties(signal?: AbortSignal): Promise<readonly PropertySummary[]> {
    return httpClient.get<readonly PropertySummary[]>('/api/rental/admin/properties', signal)
  },

  async createProperty(property: NewProperty): Promise<number> {
    const created = await httpClient.post<Created>('/api/rental/admin/properties', property)
    return created.id
  },

  /** Chuyển nhà trọ vào Thùng rác (PF25). */
  async deleteProperty(propertyId: number, confirmedCode: string): Promise<void> {
    await httpClient.delete<undefined>(
      `${adminPropertyPath(propertyId)}?confirmedCode=${encodeURIComponent(confirmedCode)}`,
    )
  },

  getTrash(signal?: AbortSignal): Promise<RentalTrash> {
    return httpClient.get<RentalTrash>('/api/rental/admin/trash', signal)
  },

  async restoreProperty(propertyId: number): Promise<void> {
    await httpClient.post<undefined>(`/api/rental/admin/trash/${String(propertyId)}/restore`, {})
  },

  /** Xoá hẳn nhà trọ trong Thùng rác cùng mọi số liệu của nó, không khôi phục được (PF25). */
  async deletePropertyPermanently(propertyId: number, confirmedCode: string): Promise<void> {
    await httpClient.delete<undefined>(
      `/api/rental/admin/trash/${String(propertyId)}?confirmedCode=${encodeURIComponent(confirmedCode)}`,
    )
  },

  async startMaintenance(propertyId: number, reason: string | null): Promise<void> {
    await httpClient.post<undefined>(`${adminPropertyPath(propertyId)}/start-maintenance`, {
      reason,
    })
  },

  async endMaintenance(propertyId: number): Promise<void> {
    await httpClient.post<undefined>(`${adminPropertyPath(propertyId)}/end-maintenance`, {})
  },

  listManagers(signal?: AbortSignal): Promise<readonly PropertyManager[]> {
    return httpClient.get<readonly PropertyManager[]>('/api/rental/admin/managers', signal)
  },

  async createManager(manager: NewManager): Promise<number> {
    const created = await httpClient.post<Created>('/api/rental/admin/managers', manager)
    return created.id
  },

  async updateManager(userId: number, changes: ManagerChanges): Promise<void> {
    await httpClient.put<undefined>(managerPath(userId), changes)
  },

  async lockManager(userId: number): Promise<void> {
    await httpClient.post<undefined>(`${managerPath(userId)}/lock`, {})
  },

  async unlockManager(userId: number): Promise<void> {
    await httpClient.post<undefined>(`${managerPath(userId)}/unlock`, {})
  },

  async resetManagerPassword(userId: number, newPassword: string): Promise<void> {
    await httpClient.post<undefined>(`${managerPath(userId)}/reset-password`, { newPassword })
  },

  listAssignableOwners(signal?: AbortSignal): Promise<readonly AssignableOwner[]> {
    return httpClient.get<readonly AssignableOwner[]>('/api/rental/admin/assignable-owners', signal)
  },

  async assignOwner(userId: number, propertyId: number): Promise<void> {
    await httpClient.put<undefined>(ownerPropertyPath(userId), { propertyId })
  },

  async unassignOwner(userId: number): Promise<void> {
    await httpClient.delete<undefined>(ownerPropertyPath(userId))
  },

  /** @param propertyId Chữ của ô chọn khu; trống là mọi khu. */
  listAllLogs(
    propertyId: string,
    filter: AuditLogFilter,
    before: number | null,
    signal?: AbortSignal,
  ): Promise<AuditLogPage> {
    return getLogs(
      auditLogPath('/api/rental/admin/audit-logs', filter, before, { propertyId }),
      signal,
    )
  },
}

async function getLogs(path: string, signal?: AbortSignal): Promise<AuditLogPage> {
  const page = await httpClient.get<RentalLogPage>(path, signal)
  return {
    nextBefore: page.nextBefore,
    items: page.items.map(({ propertyName, ...entry }) => ({
      ...entry,
      actorType: 'USER',
      place: propertyName,
    })),
  }
}
