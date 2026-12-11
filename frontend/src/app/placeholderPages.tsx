import { Link } from 'react-router'
import { LogoutButton } from '../features/auth/LogoutButton'
import { SignedInAs } from '../features/auth/SignedInAs'
import { homePath } from '../shared/homePath'
import { PageHeading } from '../shared/PageHeading'
import { serverErrorMessage } from '../shared/api/errorMessages'
import { ForbiddenView } from '../shared/screen-state/ScreenStateView'
import type { MenuItem } from './menus'
import { NavIcon } from './navIcons'
import type { AppPage } from './pages'
import './placeholderPages.css'

/** Trang chưa làm: giữ menu đúng mục 3.2 và báo rõ giai đoạn sẽ có (người dùng chọn 05/12/2026). */
export function ComingSoonPage({ page }: { page: AppPage }) {
  return (
    <>
      <PageHeading title={page.title} />
      <p>Mục này đang được xây dựng, sẽ có ở giai đoạn {page.readyInPhase}.</p>
    </>
  )
}

/** Trang danh sách liên kết, cuối cùng là Đăng xuất: "Thêm" của chủ tiệm, "Tài khoản tôi" (mục 3.2). */
export function MenuListPage({ title, items }: { title: string; items: readonly MenuItem[] }) {
  return (
    <>
      <PageHeading title={title} />
      <SignedInAs className="menu-list-user" />
      {/* Cùng kiểu danh sách Cài đặt: biểu tượng, tên, dấu › */}
      <ul className="menu-list">
        {items.map((item) => (
          <li key={item.path}>
            <Link className="menu-list-item" to={item.path}>
              <span className="menu-list-icon">
                <NavIcon path={item.path} />
              </span>
              <span className="menu-list-label">{item.label}</span>
            </Link>
          </li>
        ))}
      </ul>
      {/* Đăng xuất tách riêng, chữ đỏ, như khung tài khoản trên máy tính */}
      <div className="menu-list menu-list-logout">
        <LogoutButton className="menu-list-button" />
      </div>
    </>
  )
}

/** Quản lý khu: phần phòng trọ chưa có trên app (kế hoạch phòng trọ, R2), nên chỉ cho đăng xuất. */
export function RentalComingSoonPage() {
  return (
    <main className="app-content">
      <PageHeading title="Phòng trọ" />
      <SignedInAs className="menu-list-user" />
      <p>Phần phòng trọ đang được xây dựng.</p>
      <div className="menu-list menu-list-logout">
        <LogoutButton className="menu-list-button" />
      </div>
    </main>
  )
}

export function NotFoundPage() {
  return (
    <>
      <PageHeading title="Không tìm thấy trang" />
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
      <PageHeading title="Không có quyền" />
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
      <PageHeading title="Có lỗi" />
      <p>{serverErrorMessage}</p>
      {/* Thẻ a thường để nạp lại cả trang, bỏ trạng thái đang lỗi */}
      <a className="button" href={homePath}>
        Về Tổng quan
      </a>
    </main>
  )
}
