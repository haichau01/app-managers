import { vietnamDateOf } from '../../../shared/format/dateTime'

/** Kỳ hoá đơn là một tháng, dạng "2026-12" (17.5, quy tắc 1). */

const periodPattern = /^\d{4}-(0[1-9]|1[0-2])$/

export function currentPeriod(): string {
  return vietnamDateOf(new Date()).slice(0, 7)
}

/** Tháng ghi trên đường dẫn; thiếu, sai hoặc ở tương lai thì là tháng này. */
export function periodOrCurrent(text: string | null | undefined): string {
  const current = currentPeriod()
  return text && periodPattern.test(text) && text <= current ? text : current
}

export function shiftPeriod(period: string, months: number): string {
  const [year = 0, month = 0] = period.split('-').map(Number)
  return new Date(Date.UTC(year, month - 1 + months, 1)).toISOString().slice(0, 7)
}

/** "2026-12" thành "12/2026". */
export function formatPeriod(period: string): string {
  const [year = '', month = ''] = period.split('-')
  return `${month}/${year}`
}

/** "2026-12" thành "T12". */
export function shortMonth(period: string): string {
  return `T${period.slice(5)}`
}

export function daysInPeriod(period: string): number {
  const [year = 0, month = 0] = period.split('-').map(Number)
  return new Date(Date.UTC(year, month, 0)).getUTCDate()
}
