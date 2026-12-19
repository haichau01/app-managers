import { moreMenuItems } from './menus'
import { menuPages } from './pages'
import { MenuListPage } from './placeholderPages'
import { useBackupMenuItem } from './useBackupMenuItem'
import { useRentalMenuItem } from './useRentalMenuItem'

/** "Thêm" của chủ tiệm (mục 3.2); vào được phòng trọ thì có thêm mục sang đó (mục 17.7), cấp cao nhất có Sao lưu dữ liệu. */
export function MorePage() {
  const rentalItem = useRentalMenuItem()
  const backupItem = useBackupMenuItem()
  const items = [rentalItem, ...moreMenuItems, backupItem].filter((item) => item !== null)
  return <MenuListPage title={menuPages.more.title} items={items} />
}
