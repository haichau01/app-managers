import type { RouteObject } from 'react-router'
import { BackupImportPage } from './BackupImportPage'
import { BackupPage } from './BackupPage'

/** Trang con của Sao lưu dữ liệu (M26); nạp ở trang riêng để không bấm nhầm. */
export const backupRoutes: RouteObject[] = [
  { index: true, element: <BackupPage /> },
  { path: 'import', element: <BackupImportPage /> },
]
