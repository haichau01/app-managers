import { useSession } from '../features/auth/session'
import { canBackUpData } from '../features/auth/userRole'
import { menuReminderOf, useLastBackupDownloads } from '../features/backup/backupReminder'
import type { MenuItem } from './menus'
import { appPages } from './pages'

/** Mục Sao lưu dữ liệu, chỉ cấp cao nhất có (mục 3.2); quá 7 ngày chưa tải thì kèm câu nhắc (F50). */
export function useBackupMenuItem(): MenuItem | null {
  const { user } = useSession()
  const isAllowed = canBackUpData(user.role)
  // Không hỏi được máy chủ thì vẫn có mục, chỉ thiếu câu nhắc
  const { data: downloads } = useLastBackupDownloads(isAllowed)
  return isAllowed
    ? {
        path: appPages.backup.path,
        label: appPages.backup.title,
        note: downloads && menuReminderOf(downloads, new Date()),
      }
    : null
}
