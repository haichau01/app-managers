import { httpClient } from '../../shared/api/httpClient'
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
  readonly rent: number
  readonly maxOccupants: number
  readonly status: RoomStatus
}

export interface RoomInput {
  readonly code: string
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

/** Một dòng danh sách khu ở PM14. */
export interface PropertySummary extends PropertyChoice {
  readonly address: string | null
  readonly roomCount: number
  readonly occupiedRoomCount: number
  readonly managerNames: readonly string[]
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
  readonly propertyId: number
  readonly propertyName: string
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

  listRooms(propertyId: number, signal?: AbortSignal): Promise<readonly Room[]> {
    return httpClient.get<readonly Room[]>(`${propertyPath(propertyId)}/rooms`, signal)
  },

  getRoom(propertyId: number, roomId: string, signal?: AbortSignal): Promise<Room> {
    const path = `${propertyPath(propertyId)}/rooms/${encodeURIComponent(roomId)}`
    return httpClient.get<Room>(path, signal)
  },

  async createRoom(propertyId: number, room: RoomInput): Promise<void> {
    await httpClient.post<Created>(`${propertyPath(propertyId)}/rooms`, room)
  },

  async updateRoom(propertyId: number, roomId: number, room: RoomInput): Promise<void> {
    await httpClient.put<undefined>(`${propertyPath(propertyId)}/rooms/${String(roomId)}`, room)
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

  listPropertyLogs(
    propertyId: number,
    filter: AuditLogFilter,
    before: number | null,
    signal?: AbortSignal,
  ): Promise<AuditLogPage> {
    return getLogs(auditLogPath(`${propertyPath(propertyId)}/audit-logs`, filter, before), signal)
  },

  // Quản trị phòng trọ (PM14): chỉ cấp cao nhất

  listProperties(signal?: AbortSignal): Promise<readonly PropertySummary[]> {
    return httpClient.get<readonly PropertySummary[]>('/api/rental/admin/properties', signal)
  },

  async createProperty(property: NewProperty): Promise<number> {
    const created = await httpClient.post<Created>('/api/rental/admin/properties', property)
    return created.id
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
