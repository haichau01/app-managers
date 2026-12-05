import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { PasswordInput } from '../../auth/PasswordInput'
import { usersApi, type UserSummary } from './usersApi'
import { userNotFoundMessage, useUserFromRoute } from './useUserFromRoute'

type PasswordField = 'newPassword' | 'confirmPassword'

const fieldOrder: readonly PasswordField[] = ['newPassword', 'confirmPassword']

const passwordErrorByCode: Readonly<Record<string, string>> = {
  PASSWORD_TOO_SHORT: 'Mật khẩu mới phải có ít nhất 8 ký tự',
  PASSWORD_TOO_LONG: 'Mật khẩu mới chỉ được tối đa 128 ký tự',
}

/** Báo ở trang chi tiết sau khi đặt lại xong. */
export const passwordResetNotice =
  'Đã đặt lại mật khẩu. Báo mật khẩu mới cho người này; mọi máy của họ phải đăng nhập lại.'

/** M20: chủ tiệm đặt lại mật khẩu, gõ hai lần (T30). Mọi phiên của người đó kết thúc (mục 9.3). */
export function UserResetPasswordPage() {
  const { state, retry } = useUserFromRoute()

  return (
    <>
      <PageHeading title="Đặt lại mật khẩu" />
      <ScreenStateView state={state} emptyMessage={userNotFoundMessage} onRetry={retry}>
        {(user) => <ResetPasswordForm user={user} />}
      </ScreenStateView>
    </>
  )
}

function ResetPasswordForm({ user }: { user: UserSummary }) {
  const navigate = useNavigate()
  const [values, setValues] = useState<Record<PasswordField, string>>({
    newPassword: '',
    confirmPassword: '',
  })
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')

  const reset = useMutation({
    mutationFn: (newPassword: string) => usersApi.resetPassword(user.id, newPassword),
    onSuccess: async () => {
      await navigate('..', { relative: 'path', state: { notice: passwordResetNotice } })
    },
    onError: (error) => {
      const passwordError = error instanceof ApiError ? passwordErrorByCode[error.code] : undefined
      if (passwordError) {
        showFieldErrors({ newPassword: passwordError })
        return
      }
      setFormError(errorMessageOf(error))
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')

    const errors = validate(values)
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    reset.mutate(values.newPassword)
  }

  function renderPasswordField(field: PasswordField, label: string, hint?: string) {
    const id = `reset-password-${field}`
    return (
      <RequiredField id={id} label={label} hint={hint} error={fieldErrors[field]}>
        {(describedBy) => (
          <PasswordInput
            ref={inputRef(field)}
            id={id}
            value={values[field]}
            onChange={(value) => {
              setValues((current) => ({ ...current, [field]: value }))
            }}
            autoComplete="new-password"
            describedBy={describedBy}
            isInvalid={fieldErrors[field] !== undefined}
          />
        )}
      </RequiredField>
    )
  }

  return (
    <form className="form" noValidate onSubmit={handleSubmit}>
      <p className="note">
        Đặt mật khẩu mới cho <strong>{user.fullName}</strong> ({user.username}). Mọi máy đang dùng
        tài khoản này sẽ phải đăng nhập lại.
      </p>
      {renderPasswordField('newPassword', 'Mật khẩu mới', 'Ít nhất 8 ký tự')}
      {renderPasswordField('confirmPassword', 'Nhập lại mật khẩu mới')}
      <p className="form-error" role="alert">
        {formError}
      </p>
      <button type="submit" className="button-primary full-width" disabled={reset.isPending}>
        {reset.isPending ? 'Đang đặt lại…' : 'Đặt lại mật khẩu'}
      </button>
    </form>
  )
}

function validate(values: Record<PasswordField, string>): FieldErrors<PasswordField> {
  const errors: FieldErrors<PasswordField> = {}
  if (values.newPassword === '') {
    errors.newPassword = 'Nhập mật khẩu mới'
  }
  if (values.confirmPassword === '') {
    errors.confirmPassword = 'Nhập lại mật khẩu mới'
  } else if (values.confirmPassword !== values.newPassword) {
    errors.confirmPassword = 'Hai lần nhập mật khẩu mới chưa giống nhau'
  }
  return errors
}
