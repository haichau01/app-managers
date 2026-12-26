import { Link, useLocation } from 'react-router'
import { useSession } from '../features/auth/session'
import { canManageCarWash, hasEveryRight } from '../features/auth/userRole'
import { homePath } from '../shared/homePath'
import type { MenuItem } from './menus'
import { CarWashIcon, NavIcon, RentalIcon } from './navIcons'
import { appPages, menuPages } from './pages'
import { useRentalMenuItem } from './useRentalMenuItem'

type ModuleName = 'administration' | 'carWash' | 'rental'

interface ModuleTabsProps {
  current: ModuleName
  /** Các trang chính ở menu dưới: chỉ hiện ở đây, trang con nhường chỗ cho nội dung. */
  mainPaths: readonly string[]
}

/**
 * Đầu trang trên điện thoại: Quản trị, Rửa xe, Nhà trọ, một chạm là sang phần kia (mục 3.2, 17.7). Người chỉ vào được một phần thì
 * không có. Máy tính có nút chuyển ở menu ngang.
 */
export function ModuleTabs({ current, mainPaths }: ModuleTabsProps) {
  const { user } = useSession()
  const { pathname } = useLocation()
  const rentalItem = useRentalMenuItem()
  // Quản lý nhà trọ không vào rửa xe (mục 17.2)
  if (!canManageCarWash(user.role) || rentalItem === null || !mainPaths.includes(pathname)) {
    return null
  }

  const tabs: readonly (MenuItem & { readonly name: ModuleName })[] = [
    ...(hasEveryRight(user.role)
      ? [
          {
            name: 'administration' as const,
            path: menuPages.administration.path,
            label: menuPages.administration.title,
            icon: <NavIcon path={appPages.settings.path} />,
          },
        ]
      : []),
    { name: 'carWash', path: homePath, label: 'Rửa xe', icon: <CarWashIcon /> },
    { name: 'rental', path: rentalItem.path, label: 'Nhà trọ', icon: <RentalIcon /> },
  ]

  return (
    <nav className="module-tabs" aria-label="Chuyển phần">
      {tabs.map((tab) => (
        <Link
          key={tab.name}
          className="module-tab"
          to={tab.path}
          aria-current={tab.name === current ? 'true' : undefined}
        >
          {tab.icon}
          {tab.label}
        </Link>
      ))}
    </nav>
  )
}
