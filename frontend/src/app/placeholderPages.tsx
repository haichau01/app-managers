import { Link } from 'react-router'
import { homePath } from '../shared/homePath'
import type { MenuItem } from './menus'
import type { AppPage } from './pages'
import './placeholderPages.css'

/** Trang chưa làm: giữ menu đúng mục 3.2 và báo rõ giai đoạn sẽ có (người dùng chọn 05/12/2026). */
export function ComingSoonPage({ page }: { page: AppPage }) {
  return (
    <>
      <h1>{page.title}</h1>
      <p>Mục này đang được xây dựng, sẽ có ở giai đoạn {page.readyInPhase}.</p>
    </>
  )
}

/** Trang chỉ là danh sách liên kết: "Thêm" của chủ tiệm, "Tài khoản tôi". */
export function MenuListPage({ title, items }: { title: string; items: readonly MenuItem[] }) {
  return (
    <>
      <h1>{title}</h1>
      <ul className="menu-list">
        {items.map((item) => (
          <li key={item.path}>
            <Link to={item.path}>{item.label}</Link>
          </li>
        ))}
      </ul>
    </>
  )
}

export function NotFoundPage() {
  return (
    <>
      <h1>Không tìm thấy trang</h1>
      <p>Đường dẫn này không có trong app.</p>
      <Link className="button" to={homePath}>
        Về Tổng quan
      </Link>
    </>
  )
}
