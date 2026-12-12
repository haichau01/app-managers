import { roundedDivision } from './money'

export interface FirstMonthRent {
  /** Ngày cuối được tính của tháng đầu, dạng 2026-12-31. */
  readonly lastDate: string
  readonly days: number
  readonly amount: bigint
}

/**
 * Tiền phòng tháng đầu, để xem trước ở PM07 (mục 17.5, quy tắc 5, 6): làm tròn(giá thuê × số ngày ở ÷ số ngày của
 * tháng), ngày vào và ngày hết hạn đều tính.
 */
export function firstMonthRent(
  rent: bigint,
  startDate: string,
  endDate: string | null,
): FirstMonthRent {
  const [year = 0, month = 0, startDay = 0] = startDate.split('-').map(Number)
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  const endOfMonth = `${startDate.slice(0, 8)}${String(daysInMonth)}`
  const lastDate = endDate !== null && endDate < endOfMonth ? endDate : endOfMonth
  const days = Number(lastDate.slice(8)) - startDay + 1
  return { lastDate, days, amount: roundedDivision(rent * BigInt(days), BigInt(daysInMonth)) }
}
