import { shiftPeriod } from '../billing/billingPeriod'
import type { Lease } from '../rentalApi'

/** null khi ngày trả dùng được; máy chủ kiểm tra lại (Lease.EnsureCanMoveOutOn). */
export function moveOutDateError(
  moveOutDate: string,
  startDate: string,
  today: string,
): string | null {
  if (moveOutDate === '') {
    return 'Chọn ngày trả'
  }
  if (moveOutDate < startDate) {
    return 'Ngày trả không được trước ngày vào'
  }
  return moveOutDate > today ? 'Ngày trả không được ở tương lai' : null
}

/** Đã có hoá đơn của tháng sau tháng trả: máy chủ không cho trả phòng vào ngày này (17.5 quy tắc 17a). */
export function hasBillAfter(lease: Pick<Lease, 'bills'>, period: string): boolean {
  return lease.bills.some((bill) => bill.period > period)
}

// Máy chủ chỉ gửi 12 hoá đơn gần nhất của hợp đồng (LeasingQueries.MaxBillsOfLease)
const maxCheckedMonths = 12

/** Các tháng trước tháng trả phòng chưa có hoá đơn: trả phòng xong thì không tạo bù được nữa. */
export function unbilledPeriods(
  lease: Pick<Lease, 'startDate' | 'bills'>,
  moveOutDate: string,
): readonly string[] {
  const moveOutPeriod = moveOutDate.slice(0, 7)
  const firstPeriod = lease.startDate.slice(0, 7)
  const billed = new Set(lease.bills.map((bill) => bill.period))
  return Array.from({ length: maxCheckedMonths }, (_, index) =>
    shiftPeriod(moveOutPeriod, index - maxCheckedMonths),
  ).filter((period) => period >= firstPeriod && !billed.has(period))
}
