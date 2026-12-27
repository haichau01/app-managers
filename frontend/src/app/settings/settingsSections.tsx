import type { ReactNode } from 'react'
import type { RouteObject } from 'react-router'
import { ShopSettingsPage } from '../../features/settings/ShopSettingsPage'
import { AuditLogsPage } from '../../features/settings/audit-logs/AuditLogsPage'
import { usersRoutes } from '../../features/settings/users/usersRoutes'
import { ExpenseTypesPage } from '../../features/car-wash/cashbook/ExpenseTypesPage'
import { FundsPage } from '../../features/car-wash/cashbook/FundsPage'
import { PaymentMethodsPage } from '../../features/car-wash/cashbook/PaymentMethodsPage'
import { ownerOnly, superAdminOnly, type AppPage } from '../pages'
import {
  AuditLogsIcon,
  ExpenseTypesIcon,
  FundsIcon,
  PaymentMethodsIcon,
  ShopIcon,
  UsersIcon,
} from './settingsIcons'

export interface SettingsSection {
  /** Đường dẫn con dưới /settings. */
  readonly path: string
  readonly page: AppPage
  /** Một dòng dưới tên mục, nói mục chứa gì để chủ tiệm khỏi đoán. */
  readonly hint: string
  readonly icon: ReactNode
  /** Màu ô biểu tượng trên điện thoại, theo nhóm. */
  readonly tone: 'primary' | 'success' | 'neutral'
  /** Màn của mục; mục có trang con thì dùng `children`. Không có cả hai thì hiện câu báo giai đoạn sẽ có. */
  readonly element?: ReactNode
  readonly children?: RouteObject[]
}

export const settingsPath = '/settings'

interface SectionOptions {
  path: string
  title: string
  hint: string
  icon: ReactNode
  tone: SettingsSection['tone']
  readyInPhase: AppPage['readyInPhase']
  allowedRoles?: AppPage['allowedRoles']
  element?: ReactNode
  children?: RouteObject[]
}

function section({
  path,
  title,
  hint,
  icon,
  tone,
  readyInPhase,
  allowedRoles = ownerOnly,
  element,
  children,
}: SectionOptions): SettingsSection {
  return {
    path,
    page: { path: `${settingsPath}/${path}`, title, allowedRoles, readyInPhase },
    hint,
    icon,
    tone,
    element,
    children,
  }
}

export interface SettingsGroup {
  readonly title: string
  readonly sections: readonly SettingsSection[]
}

/**
 * Sáu mục của M20, chia nhóm trên điện thoại (sửa ở 1.40); Nhật ký chỉ cấp cao nhất thấy (sửa ở 1.46). App lắp: Thông tin tiệm, Người dùng, Nhật ký thuộc phần
 * chung (settings); Hình thức thanh toán, Tài khoản và quỹ, Loại chi thuộc car-wash (mục 13.1).
 */
export const settingsGroups: readonly SettingsGroup[] = [
  {
    title: 'Tiệm',
    sections: [
      section({
        path: 'shop',
        title: 'Thông tin tiệm',
        hint: 'Tên, địa chỉ, số điện thoại',
        icon: <ShopIcon />,
        tone: 'primary',
        readyInPhase: 1,
        element: <ShopSettingsPage />,
      }),
    ],
  },
  {
    title: 'Bán hàng',
    sections: [
      section({
        path: 'payment-methods',
        title: 'Hình thức thanh toán',
        hint: 'Tiền mặt, chuyển khoản',
        icon: <PaymentMethodsIcon />,
        tone: 'success',
        readyInPhase: 2,
        element: <PaymentMethodsPage />,
      }),
      section({
        path: 'funds',
        title: 'Tài khoản và quỹ',
        hint: 'Các quỹ và số dư ban đầu',
        icon: <FundsIcon />,
        tone: 'success',
        readyInPhase: 2,
        element: <FundsPage />,
      }),
      section({
        path: 'expense-types',
        title: 'Loại chi',
        hint: 'Tiền điện, trả lương, đi chợ...',
        icon: <ExpenseTypesIcon />,
        tone: 'success',
        readyInPhase: 3,
        element: <ExpenseTypesPage />,
      }),
    ],
  },
  {
    title: 'Người dùng',
    sections: [
      section({
        path: 'users',
        title: 'Người dùng',
        hint: 'Tài khoản, vai trò, khoá và mật khẩu',
        icon: <UsersIcon />,
        tone: 'primary',
        readyInPhase: 1,
        children: usersRoutes,
      }),
    ],
  },
  {
    title: 'Nhật ký',
    sections: [
      section({
        path: 'audit-logs',
        title: 'Nhật ký',
        hint: 'Ai đã làm gì, lúc nào',
        icon: <AuditLogsIcon />,
        tone: 'neutral',
        readyInPhase: 1,
        allowedRoles: superAdminOnly,
        element: <AuditLogsPage />,
      }),
    ],
  },
]

export const settingsSections: readonly SettingsSection[] = settingsGroups.flatMap(
  (group) => group.sections,
)
