import { useState, type SubmitEvent } from 'react'
import { PageHeader } from '../../shared/PageHeader'
import { ApiError } from '../../shared/api/ApiError'
import { errorMessageOf } from '../../shared/api/errorMessages'
import { RequiredField } from '../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../shared/form/useFieldErrors'
import { authApi } from './authApi'
import {
  emptyNewPassword,
  newPasswordErrorCodes,
  validateNewPassword,
  type NewPasswordField,
  type NewPasswordValues,
} from './newPassword'
import { NewPasswordFields } from './NewPasswordFields'
import { PasswordInput } from './PasswordInput'
import { useSession } from './session'

type PasswordField = 'currentPassword' | NewPasswordField

// Thứ tự ô trên màn: báo lỗi thì đưa focus về ô sai đầu tiên
const fieldOrder: readonly PasswordField[] = ['currentPassword', 'newPassword', 'confirmPassword']

const newPasswordLabel = 'Mật khẩu mới'

const currentPasswordWrongCode = 'CURRENT_PASSWORD_WRONG'

/** Đổi mật khẩu của chính mình (F01). Độ dài mật khẩu do máy chủ kiểm tra; React chỉ ghi gợi ý, không kiểm tra lại. */
export function ChangePasswordPage() {
  const { endSession } = useSession()
  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState<NewPasswordValues>(emptyNewPassword)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')

    const errors: FieldErrors<PasswordField> = {
      ...(currentPassword === '' ? { currentPassword: 'Nhập mật khẩu hiện tại' } : {}),
      ...validateNewPassword(newPassword, newPasswordLabel),
    }
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    setIsSubmitting(true)
    try {
      await authApi.changePassword(currentPassword, newPassword.newPassword)
      endSession('Đã đổi mật khẩu. Đăng nhập lại bằng mật khẩu mới.')
    } catch (error) {
      setIsSubmitting(false)
      const field = error instanceof ApiError ? fieldOfErrorCode(error.code) : undefined
      if (field) {
        showFieldErrors({ [field]: errorMessageOf(error) })
        return
      }
      setFormError(errorMessageOf(error))
    }
  }

  return (
    <>
      <PageHeader title="Đổi mật khẩu" />
      <p className="note">
        Đổi xong, mọi máy đang dùng tài khoản này phải đăng nhập lại bằng mật khẩu mới.
      </p>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          void handleSubmit(event)
        }}
      >
        <RequiredField
          id="change-password-currentPassword"
          label="Mật khẩu hiện tại"
          error={fieldErrors.currentPassword}
        >
          {(describedBy) => (
            <PasswordInput
              ref={inputRef('currentPassword')}
              id="change-password-currentPassword"
              value={currentPassword}
              onChange={setCurrentPassword}
              autoComplete="current-password"
              describedBy={describedBy}
              isInvalid={fieldErrors.currentPassword !== undefined}
            />
          )}
        </RequiredField>
        <NewPasswordFields
          idPrefix="change-password"
          label={newPasswordLabel}
          values={newPassword}
          errors={fieldErrors}
          onChange={setNewPassword}
          inputRef={inputRef}
        />
        {/* Luôn có trong trang để trình đọc màn hình đọc câu lỗi mới */}
        <p className="form-error" role="alert">
          {formError}
        </p>
        <button type="submit" className="button-primary full-width" disabled={isSubmitting}>
          {isSubmitting ? 'Đang đổi mật khẩu…' : 'Đổi mật khẩu'}
        </button>
      </form>
    </>
  )
}

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (docs/design/glossary.md)
function fieldOfErrorCode(code: string): PasswordField | undefined {
  if (code === currentPasswordWrongCode) {
    return 'currentPassword'
  }
  return newPasswordErrorCodes.includes(code) ? 'newPassword' : undefined
}
