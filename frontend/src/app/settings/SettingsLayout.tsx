import { Link, NavLink, Outlet, useMatch } from 'react-router'
import { PageHeading } from '../../shared/PageHeading'
import { settingsPath, settingsSections } from './settingsSections'
import './SettingsLayout.css'

/**
 * M20 Cài đặt. Điện thoại: trang danh sách mục, bấm vào mở trang của mục, có nút quay lại.
 * Máy tính: danh mục bên trái, nội dung bên phải (M20).
 */
export function SettingsLayout() {
  const isIndex = useMatch(settingsPath) !== null

  return (
    <div className="settings-layout" data-view={isIndex ? 'index' : 'section'}>
      {isIndex && <PageHeading title="Cài đặt" />}
      <div className="settings-columns">
        <nav className="settings-nav" aria-label="Mục cài đặt">
          <ul className="menu-list">
            {settingsSections.map((section) => (
              <li key={section.path}>
                <NavLink to={section.page.path}>{section.page.title}</NavLink>
              </li>
            ))}
          </ul>
        </nav>
        <div className="settings-content">
          {!isIndex && (
            <Link className="settings-back" to={settingsPath}>
              ‹ Cài đặt
            </Link>
          )}
          <Outlet />
        </div>
      </div>
    </div>
  )
}

/** Máy tính mở /settings: nội dung bên phải nhắc chọn mục (điện thoại chỉ thấy danh sách). */
export function SettingsIndexHint() {
  return <p className="note">Chọn một mục bên trái.</p>
}
