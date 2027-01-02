import type { ReactNode } from 'react'
import { StrokeIcon } from '../shared/icons/StrokeIcon'
import { appPages, menuPages } from './pages'

function OverviewIcon() {
  return (
    <StrokeIcon>
      <rect x="3.5" y="3.5" width="7" height="7" rx="1.5" />
      <rect x="13.5" y="3.5" width="7" height="7" rx="1.5" />
      <rect x="3.5" y="13.5" width="7" height="7" rx="1.5" />
      <rect x="13.5" y="13.5" width="7" height="7" rx="1.5" />
    </StrokeIcon>
  )
}

function OrdersIcon() {
  return (
    <StrokeIcon>
      <path d="M6 3h12v18l-3-2-3 2-3-2-3 2z" />
      <path d="M9 8h6" />
      <path d="M9 12h6" />
    </StrokeIcon>
  )
}

export function CreateOrderIcon() {
  return (
    <StrokeIcon>
      <path d="M12 5v14" />
      <path d="M5 12h14" />
    </StrokeIcon>
  )
}

export function CashbookIcon() {
  return (
    <StrokeIcon>
      <rect x="3" y="6" width="18" height="13" rx="2" />
      <path d="M3 10h18" />
      <path d="M16 14.5h1.5" />
    </StrokeIcon>
  )
}

function CustomersIcon() {
  return (
    <StrokeIcon>
      <circle cx="9" cy="8" r="3.5" />
      <path d="M2.5 20c0-3.6 2.9-6 6.5-6s6.5 2.4 6.5 6" />
      <path d="M16 4.6a3.5 3.5 0 0 1 0 6.8" />
      <path d="M18 14.3c2.1.7 3.5 2.8 3.5 5.7" />
    </StrokeIcon>
  )
}

function MoreIcon() {
  return (
    <StrokeIcon>
      <circle cx="5" cy="12" r="1.2" />
      <circle cx="12" cy="12" r="1.2" />
      <circle cx="19" cy="12" r="1.2" />
    </StrokeIcon>
  )
}

function AccountIcon() {
  return (
    <StrokeIcon>
      <circle cx="12" cy="8" r="4" />
      <path d="M4 21c0-4 3.6-7 8-7s8 3 8 7" />
    </StrokeIcon>
  )
}

function CategoriesIcon() {
  return (
    <StrokeIcon>
      <path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z" />
    </StrokeIcon>
  )
}

function ProductsIcon() {
  return (
    <StrokeIcon>
      <path d="M3 12V4a1 1 0 0 1 1-1h8l9 9-9 9z" />
      <circle cx="7.5" cy="7.5" r="1.5" />
    </StrokeIcon>
  )
}

function InventoryIcon() {
  return (
    <StrokeIcon>
      <path d="M3 7l9-4 9 4v10l-9 4-9-4z" />
      <path d="M3 7l9 4 9-4" />
      <path d="M12 11v10" />
    </StrokeIcon>
  )
}

function ReportsIcon() {
  return (
    <StrokeIcon>
      <path d="M3 20h18" />
      <path d="M6 20v-9" />
      <path d="M12 20V5" />
      <path d="M18 20v-6" />
    </StrokeIcon>
  )
}

function SettingsIcon() {
  return (
    <StrokeIcon>
      <path d="M4 6h9" />
      <path d="M19 6h1" />
      <circle cx="16" cy="6" r="2.5" />
      <path d="M4 12h1" />
      <path d="M11 12h9" />
      <circle cx="8" cy="12" r="2.5" />
      <path d="M4 18h9" />
      <path d="M19 18h1" />
      <circle cx="16" cy="18" r="2.5" />
    </StrokeIcon>
  )
}

function PasswordIcon() {
  return (
    <StrokeIcon>
      <circle cx="8" cy="15" r="4" />
      <path d="M11 12l9-9" />
      <path d="M16 7l3 3" />
    </StrokeIcon>
  )
}

function BackupIcon() {
  return (
    <StrokeIcon>
      <path d="M12 3v12" />
      <path d="M7 10l5 5 5-5" />
      <path d="M4 21h16" />
    </StrokeIcon>
  )
}

/** Phòng: cánh cửa có tay nắm. */
export function RoomsIcon() {
  return (
    <StrokeIcon>
      <path d="M4 21h16" />
      <path d="M6 21V4a1 1 0 0 1 1-1h10a1 1 0 0 1 1 1v17" />
      <path d="M14.5 12v1" />
    </StrokeIcon>
  )
}

/** Sang phần phòng trọ: ngôi nhà. */
export function RentalIcon() {
  return (
    <StrokeIcon>
      <path d="M3 11l9-8 9 8" />
      <path d="M5 9.5V21h14V9.5" />
      <path d="M10 21v-6h4v6" />
    </StrokeIcon>
  )
}

/** Sang phần rửa xe: ô tô. */
export function CarWashIcon() {
  return (
    <StrokeIcon>
      <path d="M3 17v-4l2-1 2-5h10l2 5 2 1v4z" />
      <path d="M5 12h14" />
      <circle cx="7.5" cy="17" r="2" />
      <circle cx="16.5" cy="17" r="2" />
    </StrokeIcon>
  )
}

export function LogoutIcon() {
  return (
    <StrokeIcon>
      <path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4" />
      <path d="M16 17l5-5-5-5" />
      <path d="M21 12H9" />
    </StrokeIcon>
  )
}

function TrashIcon() {
  return (
    <StrokeIcon>
      <path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5" />
    </StrokeIcon>
  )
}

// Biểu tượng theo đường dẫn trang của mục menu (mục 3.2)
const iconsByPath: Readonly<Record<string, () => ReactNode>> = {
  [appPages.overview.path]: OverviewIcon,
  [appPages.orders.path]: OrdersIcon,
  [appPages.newOrder.path]: CreateOrderIcon,
  [appPages.cashbook.path]: CashbookIcon,
  [appPages.customers.path]: CustomersIcon,
  [appPages.categories.path]: CategoriesIcon,
  [appPages.products.path]: ProductsIcon,
  [appPages.inventory.path]: InventoryIcon,
  [appPages.reports.path]: ReportsIcon,
  [appPages.trash.path]: TrashIcon,
  [appPages.settings.path]: SettingsIcon,
  [appPages.backup.path]: BackupIcon,
  [appPages.changePassword.path]: PasswordIcon,
  [menuPages.more.path]: MoreIcon,
  [menuPages.account.path]: AccountIcon,
}

export function NavIcon({ path }: { path: string }) {
  const Icon = iconsByPath[path]
  return Icon ? <Icon /> : null
}
