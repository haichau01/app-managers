/** "2026-12-31" thành "31/12". */
export function formatDayMonth(isoDate: string): string {
  const [, month = '', day = ''] = isoDate.split('-')
  return `${day}/${month}`
}
