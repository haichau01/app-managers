import { useQuery } from '@tanstack/react-query'
import { vietnamDateOf } from '../../shared/format/dateTime'
import { backupApi, backupQueryKeys, type BackupModule, type LastBackupDownload } from './backupApi'

// F50: nhắc khi đã quá số ngày này chưa tải
const reminderAfterDays = 7

const millisecondsPerDay = 86_400_000

export const moduleLabels: Readonly<Record<BackupModule, string>> = {
  'car-wash': 'Rửa xe',
  rental: 'Nhà trọ',
}

/** Lần tải gần nhất của từng phần; chỉ hỏi máy chủ khi người này được sao lưu. */
export function useLastBackupDownloads(isEnabled = true) {
  return useQuery({
    queryKey: backupQueryKeys.lastDownloads,
    queryFn: ({ signal }) => backupApi.listLastDownloads(signal),
    enabled: isEnabled,
  })
}

/** Câu nhắc của một phần, ví dụ "10 ngày chưa tải"; null khi chưa cần nhắc. Đếm theo ngày Việt Nam. */
export function reminderOf(download: LastBackupDownload, now: Date): string | null {
  if (download.downloadedAt === null) {
    return 'chưa tải lần nào'
  }
  const days = daysBetween(vietnamDateOf(new Date(download.downloadedAt)), vietnamDateOf(now))
  return days > reminderAfterDays ? `${String(days)} ngày chưa tải` : null
}

/** Nhắc gọn cho mục menu, ví dụ "Nhà trọ: 10 ngày chưa tải". */
export function menuReminderOf(
  downloads: readonly LastBackupDownload[],
  now: Date,
): string | undefined {
  const reminders = downloads.flatMap((download) => {
    const reminder = reminderOf(download, now)
    return reminder === null ? [] : [`${moduleLabels[download.module]}: ${reminder}`]
  })
  return reminders.length === 0 ? undefined : reminders.join(' · ')
}

function daysBetween(fromDate: string, toDate: string): number {
  return Math.round((Date.parse(toDate) - Date.parse(fromDate)) / millisecondsPerDay)
}
