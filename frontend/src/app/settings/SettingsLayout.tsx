import { NavLink, Outlet, useMatch } from 'react-router'
import { backToMore } from '../../shared/morePage'
import { PageHeader } from '../../shared/PageHeader'
import { settingsGroups, settingsPath } from './settingsSections'
import './SettingsLayout.css'

/**
 * M20 Cài đặt. Điện thoại: trang danh sách mục, bấm vào mở trang của mục, tiêu đề "Cài đặt › Mục".
 * Máy tính: menu cài đặt bên trái, nội dung bên phải (M20).
 */
export function SettingsLayout() {
  const isIndex = useMatch(settingsPath) !== null

  return (
    <div className="settings-layout" data-view={isIndex ? 'index' : 'section'}>
      {/* Máy tính: Cài đặt nằm trong nút tài khoản, menu ngang không tô mục nào nên luôn hiện tiêu đề (mục 3.2, 1.28) */}
      {isIndex && <PageHeader title="Cài đặt" back={backToMore} note="Trang quản trị rửa xe" />}
      <div className="settings-columns">
        <nav className="settings-nav" aria-label="Mục cài đặt">
          {settingsGroups.map((group) => (
            <section key={group.title} className="settings-nav-group">
              <h2 className="section-label narrow-only">{group.title}</h2>
              <ul className="settings-nav-list">
                {group.sections.map((section) => (
                  <li key={section.path}>
                    <NavLink to={section.page.path} className="settings-nav-item">
                      <span className={`settings-nav-icon settings-nav-icon-${section.tone}`}>
                        {section.icon}
                      </span>
                      <span className="settings-nav-text">
                        <span className="settings-nav-title">{section.page.title}</span>
                        <span className="settings-nav-hint">{section.hint}</span>
                      </span>
                      <span className="settings-nav-chevron" aria-hidden="true">
                        ›
                      </span>
                    </NavLink>
                  </li>
                ))}
              </ul>
            </section>
          ))}
        </nav>
        <div className="settings-content">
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
