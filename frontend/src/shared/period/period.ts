import { formatDate } from '../format/dateTime'

/**
 * Các mục nhanh của M18 có ở giai đoạn 2 (F34: Hôm nay, Tuỳ chỉnh, thêm vài mục dễ). Ngày dạng "2026-12-01" theo giờ
 * Việt Nam, như API nhận.
 */
export const periodPresets = ['TODAY', 'YESTERDAY', 'LAST_7_DAYS', 'THIS_MONTH', 'CUSTOM'] as const
export type PeriodPreset = (typeof periodPresets)[number]

export interface Period {
  readonly preset: PeriodPreset
  readonly from: string
  readonly to: string
}

export type CustomPeriodResult =
  { readonly ok: true; readonly period: Period } | { readonly ok: false; readonly reason: string }

const presetNames: Record<PeriodPreset, string> = {
  TODAY: 'Hôm nay',
  YESTERDAY: 'Hôm qua',
  LAST_7_DAYS: '7 ngày qua',
  THIS_MONTH: 'Tháng này',
  CUSTOM: 'Tuỳ chỉnh',
}

export function presetName(preset: PeriodPreset): string {
  return presetNames[preset]
}

/** Khoảng ngày của mục nhanh theo bảng M18. Tuỳ chỉnh mặc định là hôm nay. */
export function presetPeriod(preset: PeriodPreset, today: string): Period {
  switch (preset) {
    case 'TODAY':
    case 'CUSTOM':
      return { preset, from: today, to: today }
    case 'YESTERDAY': {
      const yesterday = addDays(today, -1)
      return { preset, from: yesterday, to: yesterday }
    }
    case 'LAST_7_DAYS':
      // Hôm nay và 6 ngày trước đó
      return { preset, from: addDays(today, -6), to: today }
    case 'THIS_MONTH':
      // Từ ngày 1 đến hôm nay
      return { preset, from: `${today.slice(0, 8)}01`, to: today }
  }
}

/** M18: từ ngày không sau đến ngày, không chọn ngày tương lai. */
export function customPeriod(from: string, to: string, today: string): CustomPeriodResult {
  if (from === '' || to === '') {
    return { ok: false, reason: 'Chọn đủ từ ngày và đến ngày.' }
  }
  if (from > to) {
    return { ok: false, reason: 'Từ ngày phải trước hoặc bằng đến ngày.' }
  }
  if (to > today) {
    return { ok: false, reason: 'Không chọn ngày tương lai.' }
  }
  return { ok: true, period: { preset: 'CUSTOM', from, to } }
}

/** Chữ trên nút chọn thời gian: tên mục và ngày cụ thể bên cạnh (M18). */
export function periodLabel(period: Period): string {
  const dates =
    period.from === period.to
      ? formatDate(period.from)
      : `${formatDate(period.from)} – ${formatDate(period.to)}`
  return `${presetName(period.preset)} ${dates}`
}

/** Đọc kỳ từ địa chỉ trang; sai hoặc thiếu thì Hôm nay. */
export function periodFromParams(params: URLSearchParams, today: string): Period {
  const preset = periodPresets.find((candidate) => candidate === params.get('period'))
  if (preset === undefined) {
    return presetPeriod('TODAY', today)
  }
  if (preset !== 'CUSTOM') {
    return presetPeriod(preset, today)
  }
  const custom = customPeriod(params.get('from') ?? '', params.get('to') ?? '', today)
  return custom.ok ? custom.period : presetPeriod('TODAY', today)
}

export function writePeriodParams(params: URLSearchParams, period: Period): void {
  params.set('period', period.preset)
  if (period.preset === 'CUSTOM') {
    params.set('from', period.from)
    params.set('to', period.to)
    return
  }
  params.delete('from')
  params.delete('to')
}

// Cộng ngày theo lịch, tính trên giờ UTC để không lệch vì múi giờ của máy
function addDays(isoDate: string, days: number): string {
  const date = new Date(`${isoDate}T00:00:00Z`)
  date.setUTCDate(date.getUTCDate() + days)
  return date.toISOString().slice(0, 10)
}

/** Tiêu đề nhóm ngày ở danh sách: "HÔM NAY, 01/12/2026", "HÔM QUA, ..." hoặc chỉ ngày (M08, M12). */
export function dayHeading(date: string, today: string): string {
  if (date === today) {
    return `HÔM NAY, ${formatDate(date)}`
  }
  if (date === presetPeriod('YESTERDAY', today).from) {
    return `HÔM QUA, ${formatDate(date)}`
  }
  return formatDate(date)
}

/** Kỳ thành chuỗi tham số địa chỉ trang, để mở màn khác cùng kỳ (M12 ↔ M13). */
export function periodSearch(period: Period): string {
  const params = new URLSearchParams()
  writePeriodParams(params, period)
  return params.toString()
}
