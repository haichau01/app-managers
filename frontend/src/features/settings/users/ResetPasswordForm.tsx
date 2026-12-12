import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageForCode, errorMessageOf } from '../../../shared/api/errorMessages'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { type NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import {
  emptyNewPassword,
  newPasswordErrorCodes,
  validateNewPassword,
  type NewPasswordField,
  type NewPasswordValues,
} from '../../auth/newPassword'
import { NewPasswordFields } from '../../auth/NewPasswordFields'

const fieldOrder: readonly NewPasswordField[] = ['newPassword', 'confirmPassword']

const newPasswordLabel = 'Mật khẩu mới'

/** Báo ở trang chi tiết sau khi đặt lại xong. */
const passwordResetNotice =
  'Đã đặt lại mật khẩu. Báo mật khẩu mới cho người này; mọi máy của họ phải đăng nhập lại.'

interface ResetPasswordFormProps {
  user: { readonly fullName: string; readonly username: string }
  resetPassword: (newPassword: string) => Promise<void>
}

/** Gõ mật khẩu mới hai lần (T30); xong thì về trang của người đó. */
export function ResetPasswordForm({ user, resetPassword }: ResetPasswordFormProps) {
  const navigate = useNavigate()
  const [values, setValues] = useState<NewPasswordValues>(emptyNewPassword)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')

  const reset = useMutation({
    mutationFn: resetPassword,
    onSuccess: async () => {
      await navigate('..', {
        relative: 'path',
        state: { notice: passwordResetNotice } satisfies NoticeState,
      })
    },
    onError: (error) => {
      if (error instanceof ApiError && newPasswordErrorCodes.includes(error.code)) {
        showFieldErrors({ newPassword: errorMessageForCode(error.code) })
        return
      }
      setFormError(errorMessageOf(error))
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')

    const errors = validateNewPassword(values, newPasswordLabel)
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    reset.mutate(values.newPassword)
  }

  return (
    <form className="form" noValidate onSubmit={handleSubmit}>
      <p className="note">
        Đặt mật khẩu mới cho <strong>{user.fullName}</strong> ({user.username}). Mọi máy đang dùng
        tài khoản này sẽ phải đăng nhập lại.
      </p>
      <NewPasswordFields
        idPrefix="reset-password"
        label={newPasswordLabel}
        values={values}
        errors={fieldErrors}
        onChange={setValues}
        inputRef={inputRef}
      />
      <p className="form-error" role="alert">
        {formError}
      </p>
      <button type="submit" className="button-primary full-width" disabled={reset.isPending}>
        {reset.isPending ? 'Đang đặt lại…' : 'Đặt lại mật khẩu'}
      </button>
    </form>
  )
}
