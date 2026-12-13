import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useSession } from '../../auth/session'
import { canResetPasswordOf } from '../../auth/userRole'
import { OwnAccountNote } from './OwnAccountNote'
import { OwnerPasswordNote } from './OwnerPasswordNote'
import { ResetPasswordForm } from './ResetPasswordForm'
import { usersApi } from './usersApi'
import { userNotFoundMessage, useUserFromRoute } from './useUserFromRoute'

/** M20: chủ tiệm đặt lại mật khẩu, gõ hai lần (T30). Mọi phiên của người đó kết thúc (mục 9.3). */
export function UserResetPasswordPage() {
  const { state, retry } = useUserFromRoute()
  const { user: signedInUser } = useSession()

  return (
    <>
      <BreadcrumbHeading
        to=".."
        parentLabel={state.kind === 'ready' ? state.data.fullName : 'Người dùng'}
        title="Đặt lại mật khẩu"
      />
      <ScreenStateView state={state} emptyMessage={userNotFoundMessage} onRetry={retry}>
        {/* T29, bảng 2.2: gõ thẳng đường dẫn thì nói rõ lý do, không hiện form để máy chủ từ chối */}
        {(user) => {
          if (user.id === signedInUser.userId) {
            return <OwnAccountNote />
          }
          return canResetPasswordOf(signedInUser.role, user.role) ? (
            <ResetPasswordForm
              user={user}
              resetPassword={(newPassword) => usersApi.resetPassword(user.id, newPassword)}
            />
          ) : (
            <OwnerPasswordNote />
          )
        }}
      </ScreenStateView>
    </>
  )
}
