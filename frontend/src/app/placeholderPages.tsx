import { Link } from 'react-router'
import { LogoutButton } from '../features/auth/LogoutButton'
import { nameInitial } from '../features/auth/nameInitial'
import { useSession } from '../features/auth/session'
import { SignedInAs } from '../features/auth/SignedInAs'
import { roleLabels } from '../features/settings/users/userLabels'
import { homePath } from '../shared/homePath'
import { PageHeader } from '../shared/PageHeader'
import { serverErrorMessage } from '../shared/api/errorMessages'
import { ForbiddenView } from '../shared/screen-state/ScreenStateView'
import type { MenuItem } from './menus'
import { LogoutIcon, NavIcon } from './navIcons'
import type { AppPage } from './pages'
import './placeholderPages.css'

/** Trang chưa làm: giữ menu đúng mục 3.2 và báo rõ giai đoạn sẽ có (người dùng chọn 05/12/2026). */
export function ComingSoonPage({ page }: { page: AppPage }) {
  return (
    <>
      <PageHeader title={page.title} />
      <p>Mục này đang được xây dựng, sẽ có ở giai đoạn {page.readyInPhase}.</p>
    </>
  )
}

/** Trang danh sách liên kết, cuối cùng là Đăng xuất: "Thêm" của chủ tiệm, "Tài khoản tôi" (mục 3.2). */
export function MenuListPage({ title, items }: { title: string; items: readonly MenuItem[] }) {
  const { user } = useSession()
  return (
    <>
      <PageHeader title={title} />
      <div className="menu-list-user">
        <span className="menu-list-avatar" aria-hidden="true">
          {nameInitial(user.firstName)}
        </span>
        <SignedInAs className="menu-list-user-name" />
        <span className="status-chip status-chip-primary">{roleLabels[user.role]}</span>
      </div>
      {/* Cùng kiểu danh sách Cài đặt: biểu tượng, tên, dấu › */}
      <ul className="menu-list">
        {items.map((item) => (
          <li key={item.path}>
            <Link className="menu-list-item" to={item.path}>
              <span className="menu-list-icon">{item.icon ?? <NavIcon path={item.path} />}</span>
              <span className="menu-list-label">
                {item.label}
                {item.note && <span className="menu-list-note">{item.note}</span>}
              </span>
            </Link>
          </li>
        ))}
      </ul>
      {/* Đăng xuất tách riêng, chữ đỏ, như khung tài khoản trên máy tính */}
      <div className="menu-list menu-list-logout">
        <span className="menu-list-icon" aria-hidden="true">
          <LogoutIcon />
        </span>
        <LogoutButton className="menu-list-button" />
      </div>
    </>
  )
}

export function NotFoundPage() {
  return (
    <>
      <PageHeader title="Không tìm thấy trang" />
      <p>Đường dẫn này không có trong app.</p>
      <Link className="button" to={homePath}>
        Về Tổng quan
      </Link>
    </>
  )
}

/** Cả trang không có quyền: có tiêu đề để trình đọc màn hình đọc được (mục 7.0). */
export function ForbiddenPage() {
  return (
    <>
      <PageHeader title="Không có quyền" />
      <ForbiddenView />
    </>
  )
}

/**
 * Lỗi khi vẽ màn: chỉ hiện câu chung, không hiện nội dung lỗi (mục 7.0, 11.3).
 * Thay trang lỗi mặc định của react-router, trang đó in thông báo lỗi và ở bản dev in cả stack.
 */
export function RouteErrorPage() {
  return (
    <main className="app-content">
      <PageHeader title="Có lỗi" />
      <p>{serverErrorMessage}</p>
      {/* Thẻ a thường để nạp lại cả trang, bỏ trạng thái đang lỗi */}
      <a className="button" href={homePath}>
        Về Tổng quan
      </a>
    </main>
  )
}
