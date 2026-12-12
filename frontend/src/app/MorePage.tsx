import { moreMenuItems } from './menus'
import { menuPages } from './pages'
import { MenuListPage } from './placeholderPages'
import { useRentalMenuItem } from './useRentalMenuItem'

/** "Thêm" của chủ tiệm (mục 3.2); vào được phòng trọ thì có thêm mục sang đó (mục 17.7). */
export function MorePage() {
  const rentalItem = useRentalMenuItem()
  const items = rentalItem ? [rentalItem, ...moreMenuItems] : moreMenuItems
  return <MenuListPage title={menuPages.more.title} items={items} />
}
