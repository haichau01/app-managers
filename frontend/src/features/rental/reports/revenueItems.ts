import type { RevenueBreakdown } from '../rentalApi'

/** Thứ tự các khoản doanh thu như bản thiết kế PM13. */
export const revenueItems = [
  { key: 'rent', label: 'Tiền phòng' },
  { key: 'electricity', label: 'Điện' },
  { key: 'water', label: 'Nước' },
  { key: 'service', label: 'Dịch vụ' },
  { key: 'other', label: 'Khác (bồi thường, bớt)' },
] as const satisfies readonly { key: keyof RevenueBreakdown; label: string }[]

/** Phần trăm của một khoản trong doanh thu, 1 số lẻ. Khoản âm hoặc chưa có doanh thu thì là 0. */
export function sharePercentOf(amount: number, total: number): number {
  return amount > 0 && total > 0 ? Math.round((amount * 1000) / total) / 10 : 0
}
