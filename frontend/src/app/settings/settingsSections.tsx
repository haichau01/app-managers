import type { ReactNode } from 'react'
import { ShopSettingsPage } from '../../features/settings/ShopSettingsPage'
import type { AppPage } from '../pages'

export interface SettingsSection {
  /** Đường dẫn con dưới /settings. */
  readonly path: string
  readonly page: AppPage
  /** Màn đã làm; chưa có thì hiện câu báo giai đoạn sẽ có. */
  readonly element?: ReactNode
}

export const settingsPath = '/settings'

function section(
  path: string,
  title: string,
  readyInPhase: AppPage['readyInPhase'],
  element?: ReactNode,
): SettingsSection {
  return {
    path,
    page: { path: `${settingsPath}/${path}`, title, allowedRoles: ['OWNER'], readyInPhase },
    element,
  }
}

/**
 * Năm mục của M20, đúng thứ tự tài liệu. App lắp: Thông tin tiệm, Người dùng, Nhật ký thuộc phần chung (settings);
 * Hình thức thanh toán, Tài khoản và quỹ thuộc car-wash, làm ở giai đoạn 2 (mục 8 thiết kế source base, 13.1).
 */
export const settingsSections: readonly SettingsSection[] = [
  section('shop', 'Thông tin tiệm', 1, <ShopSettingsPage />),
  section('users', 'Người dùng', 1),
  section('payment-methods', 'Hình thức thanh toán', 2),
  section('funds', 'Tài khoản và quỹ', 2),
  section('audit-logs', 'Nhật ký', 1),
]
