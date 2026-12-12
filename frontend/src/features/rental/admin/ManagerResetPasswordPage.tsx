import { ResetPasswordForm } from '../../settings/users/ResetPasswordForm'
import { rentalApi } from '../rentalApi'
import { ManagerScreen } from './ManagerScreen'

/** PM14: đặt lại mật khẩu của quản lý khu (PF13). Mọi phiên của người đó kết thúc. */
export function ManagerResetPasswordPage() {
  return (
    <ManagerScreen title="Đặt lại mật khẩu">
      {(manager) =>
        manager.role === 'PROPERTY_MANAGER' ? (
          <div className="rental-panel rental-form">
            <ResetPasswordForm
              user={manager}
              resetPassword={(newPassword) =>
                rentalApi.resetManagerPassword(manager.userId, newPassword)
              }
            />
          </div>
        ) : (
          <p>Tài khoản của tiệm rửa xe đặt lại mật khẩu ở Cài đặt của Rửa xe.</p>
        )
      }
    </ManagerScreen>
  )
}
