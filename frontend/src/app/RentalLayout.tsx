import { NavLink, Outlet, ScrollRestoration } from 'react-router'
import { useSession } from '../features/auth/session'
import { canManageCarWash } from '../features/auth/userRole'
import { PropertyPicker } from '../features/rental/properties/PropertyPicker'
import { useOpenPropertyId } from '../features/rental/properties/usePropertyScope'
import { BillIcon, ElectricityIcon, PropertyIcon } from '../features/rental/rentalIcons'
import { rentalPath, rentalPaths } from '../features/rental/rentalPaths'
import { useRentalAccess } from '../features/rental/useRental'
import { roleLabels } from '../features/settings/users/userLabels'
import { homePath } from '../shared/homePath'
import { OfflineBanner } from '../shared/network/OfflineBanner'
import { AccountMenu } from './AccountMenu'
import type { MenuItem } from './menus'
import { CarWashIcon, CashbookIcon, NavIcon, RentalIcon, RoomsIcon } from './navIcons'
import { ModuleSwitch } from './ModuleSwitch'
import { ModuleTabs } from './ModuleTabs'
import { appPages, menuPages } from './pages'
import { MenuListPage } from './placeholderPages'
import { useBackupMenuItem } from './useBackupMenuItem'
import './AppLayout.css'

const carWashItem: MenuItem = { path: homePath, label: 'Rửa xe', icon: <CarWashIcon /> }
const moreItem: MenuItem = {
  path: rentalPaths.more,
  label: menuPages.more.title,
  icon: <NavIcon path={menuPages.more.path} />,
}

/** Khung phòng trọ (mục 17.7). */
export function RentalLayout() {
  const { user } = useSession()
  const propertyItems = usePropertyItems()
  const { meterSheetItem, reportItem, settingsItem, adminItem } = useManagementItems()
  const desktopItems = [
    ...propertyItems.slice(0, 2),
    meterSheetItem,
    ...propertyItems.slice(2),
    reportItem,
    settingsItem,
  ].filter((item) => item !== undefined)

  return (
    <div className="app-layout">
      <OfflineBanner />
      <nav className="top-menu" aria-label="Menu ngang">
        <div className="top-menu-bar">
          {canManageCarWash(user.role) && (
            <ModuleSwitch
              current={{ label: 'Phòng trọ', icon: <RentalIcon /> }}
              other={carWashItem}
            />
          )}
          <OpenProperty />
          <RentalMenuLinks items={desktopItems} />
          <AccountMenu settings={adminItem} subtitle={roleLabels[user.role]} />
        </div>
      </nav>
      <main className="app-content">
        <ModuleTabs
          current="rental"
          mainPaths={[...propertyItems, moreItem].map((item) => item.path)}
        />
        <Outlet />
      </main>
      <ScrollRestoration />
      <nav className="bottom-menu" aria-label="Menu dưới">
        <RentalMenuLinks items={[...propertyItems, moreItem]} />
      </nav>
    </div>
  )
}

/** Khu đang mở trên menu ngang: ô đổi khu, hoặc chỉ tên khi người này có một khu. */
function OpenProperty() {
  const openPropertyId = useOpenPropertyId()
  const { data: access } = useRentalAccess()
  const property = access?.properties.find((choice) => choice.id === openPropertyId)
  if (!access || !property) {
    return null
  }
  if (access.properties.length > 1) {
    return <PropertyPicker id="menu-property" />
  }
  return (
    <span className="open-property" title={property.name}>
      <PropertyIcon />
      <span className="open-property-name">{property.name}</span>
    </span>
  )
}

function RentalMenuLinks({ items }: { items: readonly MenuItem[] }) {
  return (
    <ul>
      {items.map((item) => (
        <li key={item.label}>
          <NavLink className="menu-link" to={item.path}>
            <span className="menu-icon">{item.icon}</span>
            {item.label}
          </NavLink>
        </li>
      ))}
    </ul>
  )
}

/** Trang "Thêm" trên điện thoại: chốt chỉ số, báo cáo, quản trị, sang rửa xe, tài khoản. */
export function RentalMorePage() {
  const { user } = useSession()
  const { meterSheetItem, reportItem, settingsItem, adminItem } = useManagementItems()
  const backupItem = useBackupMenuItem() ?? undefined
  const items = [
    meterSheetItem && { ...meterSheetItem, label: 'Chốt chỉ số' },
    reportItem,
    settingsItem && { ...settingsItem, label: 'Quản trị nhà trọ' },
    adminItem,
    canManageCarWash(user.role) ? carWashItem : undefined,
    backupItem,
    { path: appPages.changePassword.path, label: appPages.changePassword.title },
  ].filter((item) => item !== undefined)

  return <MenuListPage title={menuPages.more.title} items={items} />
}

/** Khu đang mở; ở trang không thuộc khu nào của mình thì là khu đầu tiên của mình. */
function useCurrentPropertyId(): number | undefined {
  const openPropertyId = useOpenPropertyId()
  const { data: access } = useRentalAccess()
  const choices = access?.properties ?? []
  // Khu trên đường dẫn có thể vừa bị bỏ giao: menu phải dẫn về khu còn vào được
  return choices.find((choice) => choice.id === openPropertyId)?.id ?? choices[0]?.id
}

/** Các mục làm việc hằng ngày của khu. Chưa có khu nào thì chỉ còn trang bắt đầu. */
function usePropertyItems(): readonly MenuItem[] {
  const propertyId = useCurrentPropertyId()
  if (propertyId === undefined) {
    return [{ path: rentalPath, label: 'Phòng', icon: <RoomsIcon /> }]
  }
  return [
    {
      path: rentalPaths.overview(propertyId),
      label: appPages.overview.title,
      icon: <NavIcon path={appPages.overview.path} />,
    },
    { path: rentalPaths.rooms(propertyId), label: 'Phòng', icon: <RoomsIcon /> },
    { path: rentalPaths.bills(propertyId), label: 'Hoá đơn', icon: <BillIcon /> },
    { path: rentalPaths.cashbook(propertyId), label: 'Sổ quỹ', icon: <CashbookIcon /> },
  ]
}

function useManagementItems(): {
  meterSheetItem?: MenuItem
  reportItem?: MenuItem
  settingsItem?: MenuItem
  adminItem?: MenuItem
} {
  const propertyId = useCurrentPropertyId()
  const { data: access } = useRentalAccess()
  return {
    // Mỗi tháng làm một lần nên điện thoại để ở trang Thêm, nhường chỗ ở menu dưới
    meterSheetItem:
      propertyId === undefined
        ? undefined
        : {
            path: rentalPaths.meterSheet(propertyId),
            label: 'Chỉ số',
            icon: <ElectricityIcon />,
          },
    reportItem:
      propertyId === undefined
        ? undefined
        : {
            path: rentalPaths.report(propertyId),
            label: appPages.reports.title,
            icon: <NavIcon path={appPages.reports.path} />,
          },
    settingsItem:
      propertyId === undefined
        ? undefined
        : {
            path: rentalPaths.propertySettings(propertyId),
            label: 'Quản trị',
            icon: <PropertyIcon />,
          },
    adminItem: access?.isSuperAdmin
      ? {
          path: rentalPaths.admin,
          label: 'Quản trị phòng trọ',
          icon: <NavIcon path={appPages.settings.path} />,
        }
      : undefined,
  }
}
