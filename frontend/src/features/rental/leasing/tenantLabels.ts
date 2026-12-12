import type { TenantSummary } from '../rentalApi'

/** Số điện thoại che giữa ở PM03: "0909 *** 412". */
export function maskPhone(phone: string): string {
  return `${phone.slice(0, 4)} *** ${phone.slice(-3)}`
}

/** Số CCCD che nửa sau ở PM06: "079 096 ••• •••". */
export function maskIdNumber(idNumber: string): string {
  const masked = idNumber.slice(0, 6) + '•'.repeat(Math.max(idNumber.length - 6, 0))
  return masked.replace(/(.{3})(?=.)/g, '$1 ')
}

/** Có số và đủ ảnh hai mặt. */
export function hasFullIdentity(tenant: TenantSummary): boolean {
  return tenant.hasIdNumber && tenant.hasFrontPhoto && tenant.hasBackPhoto
}

/** "2 người · 1 xe"; không có xe thì chỉ "3 người". */
export function occupancyOf(lease: {
  readonly occupantCount: number
  readonly vehicleCount: number
}): string {
  const occupants = `${String(lease.occupantCount)} người`
  return lease.vehicleCount === 0 ? occupants : `${occupants} · ${String(lease.vehicleCount)} xe`
}
