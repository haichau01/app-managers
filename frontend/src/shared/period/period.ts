import { formatDate } from '../format/dateTime'

/**
 * Các mục nhanh của M18 theo thứ tự trên bảng chọn. Ngày dạng "2026-12-01" theo giờ Việt Nam, như API nhận.
 */
export const periodPresets = [
  'TODAY',
  'YESTERDAY',
  'THIS_WEEK',
  'LAST_7_DAYS',
  'THIS_MONTH',
  'LAST_MONTH',
  'ALL_TIME',
  'CUSTOM',
] as const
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
  THIS_WEEK: 'Tuần này',
  LAST_7_DAYS: '7 ngày qua',
  THIS_MONTH: 'Tháng này',
  LAST_MONTH: 'Tháng trước',
  ALL_TIME: 'Toàn thời gian',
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
    case 'THIS_WEEK':
      // Từ thứ Hai đến hôm nay
      return { preset, from: addDays(today, -daysSinceMonday(today)), to: today }
    case 'LAST_7_DAYS':
      // Hôm nay và 6 ngày trước đó
      return { preset, from: addDays(today, -6), to: today }
    case 'THIS_MONTH':
      // Từ ngày 1 đến hôm nay
      return { preset, from: firstOfMonth(today), to: today }
    case 'LAST_MONTH': {
      // Trọn tháng trước: từ ngày 1 đến ngày trước ngày 1 tháng này
      const lastDay = addDays(firstOfMonth(today), -1)
      return { preset, from: firstOfMonth(lastDay), to: lastDay }
    }
    case 'ALL_TIME':
      return { preset, from: allTimeStart, to: today }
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
  // Ngày bắt đầu của Toàn thời gian là ngày kỹ thuật, không có ý nghĩa với người dùng
  if (period.preset === 'ALL_TIME') {
    return presetName(period.preset)
  }
  return `${presetName(period.preset)} ${periodDates(period)}`
}

/** Chỉ phần ngày: "07/12/2026" hoặc "01/12/2026 – 07/12/2026"; Toàn thời gian không có ngày. */
export function periodDates(period: Period): string {
  if (period.preset === 'ALL_TIME') {
    return ''
  }
  return period.from === period.to
    ? formatDate(period.from)
    : `${formatDate(period.from)} – ${formatDate(period.to)}`
}

/** Đọc kỳ từ địa chỉ trang; sai hoặc thiếu thì lấy `fallback`. */
export function periodFromParams(
  params: URLSearchParams,
  today: string,
  fallback: PeriodPreset = 'TODAY',
): Period {
  const preset = periodPresets.find((candidate) => candidate === params.get('period'))
  if (preset === undefined) {
    return presetPeriod(fallback, today)
  }
  if (preset !== 'CUSTOM') {
    return presetPeriod(preset, today)
  }
  const custom = customPeriod(params.get('from') ?? '', params.get('to') ?? '', today)
  return custom.ok ? custom.period : presetPeriod(fallback, today)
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

// Máy chủ nhận từ ngày này; tiệm chưa có dữ liệu nào trước đó (ReportPeriod)
const allTimeStart = '2000-01-01'

function firstOfMonth(isoDate: string): string {
  return `${isoDate.slice(0, 8)}01`
}

// Thứ Hai là 0, Chủ nhật là 6
function daysSinceMonday(isoDate: string): number {
  return (new Date(`${isoDate}T00:00:00Z`).getUTCDay() + 6) % 7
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
