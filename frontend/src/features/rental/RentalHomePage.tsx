import { PageHeading } from '../../shared/PageHeading'
import { LogoutButton } from '../auth/LogoutButton'
import { SignedInAs } from '../auth/SignedInAs'

/**
 * Trang đầu của phòng trọ (mục 17.7). Chưa có màn nào (kế hoạch phòng trọ, R2 trở đi), nên chỉ báo và cho đăng xuất.
 * Module tách rời rửa xe (D2): thư mục này không import car-wash.
 */
export function RentalHomePage() {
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
