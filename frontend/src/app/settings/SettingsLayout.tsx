import { NavLink, Outlet, useMatch } from 'react-router'
import { BackLink } from '../../shared/BackLink'
import { PageHeading } from '../../shared/PageHeading'
import { settingsPath, settingsSections } from './settingsSections'
import './SettingsLayout.css'

/**
 * M20 Cài đặt. Điện thoại: trang danh sách mục, bấm vào mở trang của mục, có nút quay lại.
 * Máy tính: menu cài đặt bên trái, nội dung bên phải (M20).
 */
export function SettingsLayout() {
  const isIndex = useMatch(settingsPath) !== null
  // Trang gốc của một mục quay về danh sách mục; trang con (thêm, sửa người dùng...) tự có nút về trang cha của nó
  const isSectionRoot = useMatch(`${settingsPath}/:section`) !== null

  return (
    <div className="settings-layout" data-view={isIndex ? 'index' : 'section'}>
      {/* Máy tính: Cài đặt nằm trong nút tài khoản, menu ngang không tô mục nào nên luôn hiện tiêu đề (mục 3.2, 1.28) */}
      {isIndex && <PageHeading title="Cài đặt" />}
      <div className="settings-columns">
        <nav className="settings-nav" aria-label="Mục cài đặt">
          <ul className="settings-nav-list">
            {settingsSections.map((section) => (
              <li key={section.path}>
                <NavLink to={section.page.path} className="settings-nav-item">
                  <span className="settings-nav-icon">{section.icon}</span>
                  <span className="settings-nav-text">
                    <strong className="settings-nav-title">{section.page.title}</strong>
                    <span className="settings-nav-hint">{section.hint}</span>
                  </span>
                  <span className="settings-nav-chevron" aria-hidden="true">
                    ›
                  </span>
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>
        <div className="settings-content">
          {isSectionRoot && <BackLink to={settingsPath} label="Cài đặt" />}
          <Outlet />
        </div>
      </div>
    </div>
  )
}

/** Máy tính mở /settings: nội dung bên phải nhắc chọn mục (điện thoại chỉ thấy danh sách). */
export function SettingsIndexHint() {
  return (
    <div className="settings-empty">
      <p>Chọn một mục bên trái để xem và sửa.</p>
    </div>
  )
}
