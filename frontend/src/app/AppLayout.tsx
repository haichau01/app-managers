import { NavLink, Outlet, ScrollRestoration } from 'react-router'
import { NavIcon } from './navIcons'
import type { CarWashRole } from '../features/auth/userRole'
import { DraftOrderProvider } from '../features/car-wash/sales/ui/DraftOrderContext'
import { OfflineSyncRunner } from '../features/car-wash/offline-sync/OfflineSyncRunner'
import { SyncBanner } from '../features/car-wash/offline-sync/SyncBanner'
import { SalesLogoutGuard } from '../features/car-wash/sales/ui/SalesLogoutGuard'
import { AccountMenu } from './AccountMenu'
import { bottomMenus, topMenus, type MenuItem, type RoleMenu } from './menus'
import './AppLayout.css'

/** Khung chung: dải mất mạng, menu ngang từ 1.200 px, menu dưới khi hẹp hơn (mục 3.2, 8.6). */
export function AppLayout({ role }: { role: CarWashRole }) {
  // Đơn đang nhập sống qua mọi trang, để đi M10, M11 rồi quay lại vẫn còn (F09, mục 3.3); menu tài khoản cần biết đơn
  // khi đăng xuất (N28)
  return (
    <DraftOrderProvider>
      <SalesLogoutGuard>
        <div className="app-layout">
          <OfflineSyncRunner />
          <SyncBanner />
          <nav className="top-menu" aria-label="Menu ngang">
            <div className="top-menu-bar">
              <MenuLinks menu={topMenus[role]} />
              <AccountMenu />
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
      </SalesLogoutGuard>
    </DraftOrderProvider>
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
