import { NavLink, Outlet, ScrollRestoration, useLocation } from 'react-router'
import { CarWashIcon, NavIcon } from './navIcons'
import { canManageCarWash, type CarWashRole } from '../features/auth/userRole'
import { SyncBanner } from '../features/car-wash/offline-sync/SyncBanner'
import { SyncStatus } from '../features/car-wash/offline-sync/SyncStatus'
import { PageHeaderStatusContext } from '../shared/PageHeaderStatus'
import { AccountMenu } from './AccountMenu'
import { MenuDropdown } from './MenuDropdown'
import { ModuleSwitch } from './ModuleSwitch'
import { ModuleTabs } from './ModuleTabs'
import { bottomMenus, topMenus, topMoreMenus, type MenuItem, type RoleMenu } from './menus'
import { appPages, menuPages } from './pages'
import { useRentalMenuItem } from './useRentalMenuItem'
import './AppLayout.css'

const compactSyncStatus = <SyncStatus isCompact />

const settingsItem: MenuItem = { path: appPages.settings.path, label: appPages.settings.title }

/**
 * Khung rửa xe: menu ngang một hàng từ 1.200 px, menu dưới khi hẹp hơn (mục 3.2, 8.6). Mất mạng báo bằng nút nhỏ trên
 * thanh đầu trang (sửa ở 1.41); trang chưa có thanh trắng thì vẫn dùng dải vàng (CSS ẩn dải khi đã có nút).
 */
export function AppLayout({ role }: { role: CarWashRole }) {
  const rentalItem = useRentalMenuItem()
  const topMenu = topMenus[role]
  const bottomMenu = bottomMenus[role]
  const { pathname } = useLocation()

  return (
    <div className="app-layout">
      <SyncBanner />
      <PageHeaderStatusContext value={compactSyncStatus}>
        <nav className="top-menu" aria-label="Menu ngang">
          <div className="top-menu-bar">
            {rentalItem && (
              <ModuleSwitch
                current={{ label: 'Rửa xe', icon: <CarWashIcon /> }}
                other={rentalItem}
              />
            )}
            <ul className="top-menu-links">
              {topMenu.before.map((item) => (
                <MenuLink key={item.path} item={item} />
              ))}
              {topMoreMenus[role].length > 0 && (
                <li>
                  <MenuDropdown label={menuPages.more.title} items={topMoreMenus[role]} />
                </li>
              )}
            </ul>
            <SyncStatus />
            <NavLink className="menu-create-order" to={topMenu.createOrder.path}>
              <CreateOrderLabel item={topMenu.createOrder} />
            </NavLink>
            <AccountMenu settings={canManageCarWash(role) ? settingsItem : undefined} />
          </div>
        </nav>
        <main className="app-content">
          <ModuleTabs
            current={pathname === menuPages.administration.path ? 'administration' : 'carWash'}
            mainPaths={[
              menuPages.administration.path,
              ...[...bottomMenu.before, ...bottomMenu.after].map((item) => item.path),
            ]}
          />
          <Outlet />
        </main>
        {/* Trang mới mở ở đầu trang; quay lại thì về đúng chỗ đã cuộn (mục 3.3) */}
        <ScrollRestoration />
        <nav className="bottom-menu" aria-label="Menu dưới">
          <BottomMenuLinks menu={bottomMenu} />
        </nav>
      </PageHeaderStatusContext>
    </div>
  )
}

function BottomMenuLinks({ menu }: { menu: RoleMenu }) {
  return (
    <ul>
      {menu.before.map((item) => (
        <MenuLink key={item.path} item={item} />
      ))}
      <li className="menu-create-order-item">
        <NavLink className="menu-create-order" to={menu.createOrder.path}>
          <CreateOrderLabel item={menu.createOrder} />
        </NavLink>
      </li>
      {menu.after.map((item) => (
        <MenuLink key={item.path} item={item} />
      ))}
    </ul>
  )
}

function CreateOrderLabel({ item }: { item: MenuItem }) {
  return (
    <>
      <span className="menu-icon">
        <NavIcon path={item.path} />
      </span>
      {item.label}
    </>
  )
}

function MenuLink({ item }: { item: MenuItem }) {
  // Trang con (chi tiết, báo cáo khác) vẫn sáng mục cha; riêng Tạo đơn hàng (/orders/new) có nút riêng nên Đơn hàng không sáng
  const { pathname } = useLocation()
  return (
    <li>
      <NavLink
        className="menu-link"
        to={item.path}
        end={pathname.startsWith(appPages.newOrder.path)}
      >
        {/* Biểu tượng chỉ hiện ở menu dưới (CSS); menu ngang chỉ có chữ */}
        <span className="menu-icon">
          <NavIcon path={item.path} />
        </span>
        {item.label}
      </NavLink>
    </li>
  )
}
