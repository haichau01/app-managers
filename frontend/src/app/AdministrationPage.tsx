import { rentalPaths } from '../features/rental/rentalPaths'
import { LogsIcon, ManagersIcon, PropertyIcon } from '../features/rental/rentalIcons'
import type { MenuItem } from './menus'
import { appPages, menuPages } from './pages'
import { MenuListPage } from './placeholderPages'
import { settingsSections } from './settings/settingsSections'
import { useBackupMenuItem } from './useBackupMenuItem'

const carWashItems: readonly MenuItem[] = settingsSections.map((section) => ({
  path: section.page.path,
  label: `${section.page.title} rửa xe`,
  icon: section.icon,
}))

const rentalItems: readonly MenuItem[] = [
  { path: rentalPaths.admin, label: 'Danh sách nhà trọ', icon: <PropertyIcon /> },
  { path: rentalPaths.managers, label: 'Người quản lý nhà trọ', icon: <ManagersIcon /> },
  { path: rentalPaths.adminLogs, label: 'Nhật ký nhà trọ', icon: <LogsIcon /> },
]

/** Phần Quản trị: mọi việc quản trị của rửa xe và nhà trọ ở một trang, chỉ quản trị và cấp cao nhất (mục 3.2). */
export function AdministrationPage() {
  const backupItem = useBackupMenuItem()
  const items = [
    ...carWashItems,
    ...rentalItems,
    backupItem,
    { path: appPages.changePassword.path, label: appPages.changePassword.title },
  ].filter((item) => item !== null)
  return <MenuListPage title={menuPages.administration.title} items={items} />
}
