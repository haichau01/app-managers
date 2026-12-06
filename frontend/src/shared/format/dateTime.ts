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
