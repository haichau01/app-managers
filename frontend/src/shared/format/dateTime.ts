// Mục 16.2: lưu UTC, hiện và chia ngày theo giờ Việt Nam, dù máy đang đặt múi giờ nào
const vietnamTimeZone = 'Asia/Ho_Chi_Minh'

const dateTimeFormat = new Intl.DateTimeFormat('en-GB', {
  timeZone: vietnamTimeZone,
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
})

/** "13:46", giờ Việt Nam, cho câu như "đã thu tiền lúc 13:46" (M06). */
export function formatTime(isoInstant: string): string {
  return formatDateTime(isoInstant).slice(-5)
}

/** Mục 8: "02/12/2026 13:46", giờ 24. */
export function formatDateTime(isoInstant: string): string {
  const parts = dateTimeFormat.formatToParts(new Date(isoInstant))
  const part = (type: Intl.DateTimeFormatPartTypes) =>
    parts.find((candidate) => candidate.type === type)?.value ?? ''
  return `${part('day')}/${part('month')}/${part('year')} ${part('hour')}:${part('minute')}`
}

/** "02/12 13:46" cho dòng hẹp; năm khác năm nay thì vẫn ghi đủ. */
export function formatShortDateTime(isoInstant: string, now = new Date()): string {
  const full = formatDateTime(isoInstant)
  const thisYear = `/${vietnamDateOf(now).slice(0, 4)}`
  return full.replace(thisYear, '')
}

const isoDateFormat = new Intl.DateTimeFormat('en-CA', {
  timeZone: vietnamTimeZone,
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
})

/** Ngày theo giờ Việt Nam dạng "2026-12-01", như API nhận (mục 16.2: chia ngày theo Asia/Ho_Chi_Minh). */
export function vietnamDateOf(instant: Date): string {
  return isoDateFormat.format(instant)
}

/** "2026-12-01" thành "01/12/2026" (mục 8). */
export function formatDate(isoDate: string): string {
  const [year, month, day] = isoDate.split('-')
  return `${day ?? ''}/${month ?? ''}/${year ?? ''}`
}

/** Giờ Việt Nam dạng "2026-12-01T13:46" cho ô `datetime-local` (M14 ghi lùi ngày). */
export function vietnamDateTimeInputOf(instant: Date): string {
  const [date = '', time = ''] = formatDateTime(instant.toISOString()).split(' ')
  const [day, month, year] = date.split('/')
  return `${year ?? ''}-${month ?? ''}-${day ?? ''}T${time}`
}

/** Ô `datetime-local` theo giờ Việt Nam thành thời điểm có múi giờ cho API; Việt Nam không đổi giờ theo mùa. */
export function instantOfVietnamDateTimeInput(value: string): string {
  return `${value}:00+07:00`
}
