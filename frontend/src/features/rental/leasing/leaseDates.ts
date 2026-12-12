/** Các phép tính ngày của hợp đồng; ngày dạng "2026-12-01", không có giờ nên không lệch múi giờ. */

/** PF09, mục 17.3: hợp đồng hết hạn trong 30 ngày thì nhắc. */
const expiringSoonDays = 30

/** Hợp đồng một năm: vào 10/12/2026 thì hết hạn 09/12/2027. */
export function defaultEndDate(startDate: string): string {
  const [year = 0, month = 0, day = 0] = startDate.split('-').map(Number)
  return isoDateOf(Date.UTC(year + 1, month - 1, day - 1))
}

export function isExpiringSoon(endDate: string, today: string): boolean {
  return endDate <= addDays(today, expiringSoonDays)
}

/** "2026-12-31" thành "31/12". */
export function formatDayMonth(isoDate: string): string {
  const [, month = '', day = ''] = isoDate.split('-')
  return `${day}/${month}`
}

function addDays(isoDate: string, days: number): string {
  const [year = 0, month = 0, day = 0] = isoDate.split('-').map(Number)
  return isoDateOf(Date.UTC(year, month - 1, day + days))
}

function isoDateOf(utcTime: number): string {
  return new Date(utcTime).toISOString().slice(0, 10)
}
