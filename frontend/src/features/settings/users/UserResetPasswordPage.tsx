import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useSession } from '../../auth/session'
import { OwnAccountNote } from './OwnAccountNote'
import { ResetPasswordForm } from './ResetPasswordForm'
import { usersApi } from './usersApi'
import { userNotFoundMessage, useUserFromRoute } from './useUserFromRoute'

/** M20: chủ tiệm đặt lại mật khẩu, gõ hai lần (T30). Mọi phiên của người đó kết thúc (mục 9.3). */
export function UserResetPasswordPage() {
  const { state, retry } = useUserFromRoute()
  const signedInUserId = useSession().user.userId

  return (
    <>
      <BreadcrumbHeading
        to=".."
        parentLabel={state.kind === 'ready' ? state.data.fullName : 'Người dùng'}
        title="Đặt lại mật khẩu"
      />
      <ScreenStateView state={state} emptyMessage={userNotFoundMessage} onRetry={retry}>
        {/* T29: gõ thẳng đường dẫn của chính mình thì chỉ đường, không hiện form để máy chủ từ chối */}
        {(user) =>
          user.id === signedInUserId ? (
            <OwnAccountNote />
          ) : (
            <ResetPasswordForm
              user={user}
              resetPassword={(newPassword) => usersApi.resetPassword(user.id, newPassword)}
            />
          )
        }
      </ScreenStateView>
    </>
  )
}
