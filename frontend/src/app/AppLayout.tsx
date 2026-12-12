import { Link, NavLink, Outlet, ScrollRestoration } from 'react-router'
import { NavIcon } from './navIcons'
import { canManageCarWash, type CarWashRole } from '../features/auth/userRole'
import { SyncBanner } from '../features/car-wash/offline-sync/SyncBanner'
import { AccountMenu } from './AccountMenu'
import { bottomMenus, topMenus, type MenuItem, type RoleMenu } from './menus'
import { appPages } from './pages'
import { useRentalMenuItem } from './useRentalMenuItem'
import './AppLayout.css'

const settingsItem: MenuItem = { path: appPages.settings.path, label: appPages.settings.title }

/** Khung chung: dải mất mạng, menu ngang từ 1.200 px, menu dưới khi hẹp hơn (mục 3.2, 8.6). */
export function AppLayout({ role }: { role: CarWashRole }) {
  const rentalItem = useRentalMenuItem()

  return (
    <div className="app-layout">
      <SyncBanner />
      <nav className="top-menu" aria-label="Menu ngang">
        <div className="top-menu-bar">
          <MenuLinks menu={topMenus[role]} />
          {rentalItem && (
            <Link className="button module-switch" to={rentalItem.path}>
              {rentalItem.label}
            </Link>
          )}
          <AccountMenu settings={canManageCarWash(role) ? settingsItem : undefined} />
        </div>
      </nav>
      <main className="app-content">
        <Outlet />
      </main>
      {/* Trang mới mở ở đầu trang; quay lại thì về đúng chỗ đã cuộn (mục 3.3) */}
      <ScrollRestoration />
      <nav className="bottom-menu" aria-label="Menu dưới">
        <MenuLinks menu={bottomMenus[role]} />
      </nav>
    </div>
  )
}

function MenuLinks({ menu }: { menu: RoleMenu }) {
  return (
    <ul>
      {menu.before.map((item) => (
        <MenuLink key={item.path} item={item} />
      ))}
      <li className="menu-create-order-item">
        <NavLink className="menu-create-order" to={menu.createOrder.path}>
          <span className="menu-icon">
            <NavIcon path={menu.createOrder.path} />
          </span>
          {menu.createOrder.label}
        </NavLink>
      </li>
      {menu.after.map((item) => (
        <MenuLink key={item.path} item={item} />
      ))}
    </ul>
  )
}

function MenuLink({ item }: { item: MenuItem }) {
  // Chỉ sáng khi đúng đường dẫn: đang Tạo đơn hàng (/orders/new) thì Đơn hàng không sáng cùng
  return (
    <li>
      <NavLink className="menu-link" to={item.path} end>
        {/* Biểu tượng chỉ hiện ở menu dưới (CSS); menu ngang chỉ có chữ */}
        <span className="menu-icon">
          <NavIcon path={item.path} />
        </span>
        {item.label}
      </NavLink>
    </li>
  )
}
