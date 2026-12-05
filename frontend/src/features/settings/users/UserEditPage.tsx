import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useSession } from '../../auth/session'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { UserProfileFields, type ProfileField, type ProfileValues } from './UserProfileFields'
import { usersApi, type UserChanges, type UserSummary } from './usersApi'
import { userNotFoundMessage, useUserFromRoute } from './useUserFromRoute'
import { useRefreshUsers } from './useUsers'

const fieldOrder: readonly ProfileField[] = ['lastName', 'firstName']

/** M20: sửa người dùng, chỉ họ tên và vai trò (T28). */
export function UserEditPage() {
  const { state, retry } = useUserFromRoute()

  return (
    <>
      <PageHeading title="Sửa người dùng" />
      <ScreenStateView state={state} emptyMessage={userNotFoundMessage} onRetry={retry}>
        {(user) => <UserEditForm user={user} />}
      </ScreenStateView>
    </>
  )
}

function UserEditForm({ user }: { user: UserSummary }) {
  const navigate = useNavigate()
  const refreshUsers = useRefreshUsers()
  const isSelf = useSession().user.userId === user.id
  const [profile, setProfile] = useState<ProfileValues>({
    lastName: user.lastName ?? '',
    firstName: user.firstName,
    role: user.role,
  })
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')

  const save = useMutation({
    mutationFn: (changes: UserChanges) => usersApi.update(user.id, changes),
    onSuccess: async () => {
      await refreshUsers()
      await navigate('..', { relative: 'path' })
    },
    onError: (error) => {
      if (error instanceof ApiError && error.code === 'INVALID_NAME') {
        showFieldErrors({ firstName: 'Nhập tên, tối đa 50 ký tự' })
        return
      }
      setFormError(errorMessageOf(error))
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')

    const errors: FieldErrors<ProfileField> =
      profile.firstName.trim() === '' ? { firstName: 'Nhập tên' } : {}
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    save.mutate({
      lastName: emptyToNull(profile.lastName),
      firstName: profile.firstName,
      role: profile.role,
    })
  }

  return (
    <form className="form" noValidate onSubmit={handleSubmit}>
      <p className="note">Tên đăng nhập: {user.username} (không đổi được)</p>
      <UserProfileFields
        idPrefix="edit-user"
        values={profile}
        errors={fieldErrors}
        onChange={setProfile}
        inputRef={inputRef}
        roleLockedReason={
          isSelf ? 'Không tự đổi vai trò của mình. Nhờ chủ tiệm khác làm.' : undefined
        }
      />
      <p className="form-error" role="alert">
        {formError}
      </p>
      <button type="submit" className="button-primary full-width" disabled={save.isPending}>
        {save.isPending ? 'Đang lưu…' : 'Lưu'}
      </button>
    </form>
  )
}
