import { skipToken, useQuery, useQueryClient } from '@tanstack/react-query'
import { rentalApi, type MoveOutInput } from './rentalApi'

// Mọi dữ liệu phòng trọ nằm dưới một khoá, ghi xong thì làm mới cả nhóm
const rentalQueryKey = ['rental'] as const

export const rentalQueryKeys = {
  access: [...rentalQueryKey, 'access'],
  property: (propertyId: number) => [...rentalQueryKey, 'property', propertyId],
  rooms: (propertyId: number) => [...rentalQueryKey, 'rooms', propertyId],
  room: (propertyId: number, roomId: string) => [...rentalQueryKey, 'room', propertyId, roomId],
  tenants: (propertyId: number) => [...rentalQueryKey, 'tenants', propertyId],
  tenant: (propertyId: number, tenantId: string) => [
    ...rentalQueryKey,
    'tenant',
    propertyId,
    tenantId,
  ],
  meterSheet: (propertyId: number, period: string) => [
    ...rentalQueryKey,
    'meter-sheet',
    propertyId,
    period,
  ],
  bills: (propertyId: number, period: string) => [...rentalQueryKey, 'bills', propertyId, period],
  bill: (propertyId: number, billId: string) => [...rentalQueryKey, 'bill', propertyId, billId],
  moveOutPreview: (propertyId: number, leaseId: number, moveOut: MoveOutInput | null) => [
    ...rentalQueryKey,
    'move-out-preview',
    propertyId,
    leaseId,
    moveOut,
  ],
  overview: (propertyId: number) => [...rentalQueryKey, 'overview', propertyId],
  report: (propertyId: number, period: string) => [...rentalQueryKey, 'report', propertyId, period],
  allReports: (period: string) => [...rentalQueryKey, 'all-reports', period],
  serviceFees: (propertyId: number) => [...rentalQueryKey, 'service-fees', propertyId],
  funds: (propertyId: number | null) => [...rentalQueryKey, 'funds', propertyId],
  fundEntries: (propertyId: number) => [...rentalQueryKey, 'fund-entries', propertyId],
  fundEntry: (propertyId: number, fundEntryId: string) => [
    ...rentalQueryKey,
    'fund-entry',
    propertyId,
    fundEntryId,
  ],
  propertyLogs: (propertyId: number) => [...rentalQueryKey, 'logs', propertyId],
  allLogs: (propertyId: string) => [...rentalQueryKey, 'all-logs', propertyId],
  properties: [...rentalQueryKey, 'properties'],
  trash: [...rentalQueryKey, 'trash'],
  propertyTrash: (propertyId: number) => [...rentalQueryKey, 'property-trash', propertyId],
  managers: [...rentalQueryKey, 'managers'],
  assignableOwners: [...rentalQueryKey, 'assignable-owners'],
} as const

/** Khu tôi vào được. Hỏi lại mỗi khi mở trang: giao khu, bảo trì có thể vừa đổi (mục 17.2). */
export function useRentalAccess(isEnabled = true) {
  return useQuery({
    queryKey: rentalQueryKeys.access,
    queryFn: ({ signal }) => rentalApi.getAccess(signal),
    enabled: isEnabled,
  })
}

/**
 * Quỹ của một khu kèm số dư hiện tại.
 * @param propertyId null khi người dùng chưa chọn khu: không gọi máy chủ.
 */
export function useFunds(propertyId: number | null) {
  return useQuery({
    queryKey: rentalQueryKeys.funds(propertyId),
    queryFn:
      propertyId === null ? skipToken : ({ signal }) => rentalApi.listFunds(propertyId, signal),
  })
}

/** Phòng kèm hợp đồng đang hiệu lực. */
export function useRoom(propertyId: number, roomId: string) {
  return useQuery({
    queryKey: rentalQueryKeys.room(propertyId, roomId),
    queryFn: ({ signal }) => rentalApi.getRoom(propertyId, roomId, signal),
  })
}

export function useProperties() {
  return useQuery({
    queryKey: rentalQueryKeys.properties,
    queryFn: ({ signal }) => rentalApi.listProperties(signal),
  })
}

export function useManagers() {
  return useQuery({
    queryKey: rentalQueryKeys.managers,
    queryFn: ({ signal }) => rentalApi.listManagers(signal),
  })
}

export function useRefreshRental() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: rentalQueryKey })
}
