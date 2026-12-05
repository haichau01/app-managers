import { useRef, useState, type RefObject, type SubmitEvent } from 'react'
import { flushSync } from 'react-dom'
import { PageHeading } from '../../shared/PageHeading'
import { ApiError } from '../../shared/api/ApiError'
import { errorMessageOf } from '../../shared/api/errorMessages'
import { RequiredField } from '../../shared/form/RequiredField'
import { authApi } from './authApi'
import { PasswordInput } from './PasswordInput'
import { useSession } from './session'

type PasswordField = 'currentPassword' | 'newPassword' | 'confirmPassword'

type FieldErrors = Partial<Record<PasswordField, string>>

// Thứ tự ô trên màn: báo lỗi thì đưa focus về ô sai đầu tiên
const fieldOrder: readonly PasswordField[] = ['currentPassword', 'newPassword', 'confirmPassword']

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (.claude/glossary.md)
const fieldByErrorCode: Readonly<Record<string, PasswordField>> = {
  CURRENT_PASSWORD_WRONG: 'currentPassword',
  PASSWORD_TOO_SHORT: 'newPassword',
  PASSWORD_TOO_LONG: 'newPassword',
}

/** Đổi mật khẩu của chính mình (F01). Độ dài mật khẩu do máy chủ kiểm tra; React chỉ ghi gợi ý, không kiểm tra lại. */
export function ChangePasswordPage() {
  const { endAfterPasswordChange } = useSession()
  const [values, setValues] = useState<Record<PasswordField, string>>({
    currentPassword: '',
    newPassword: '',
    confirmPassword: '',
  })
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [formError, setFormError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const inputRefs: Record<PasswordField, RefObject<HTMLInputElement | null>> = {
    currentPassword: useRef<HTMLInputElement>(null),
    newPassword: useRef<HTMLInputElement>(null),
    confirmPassword: useRef<HTMLInputElement>(null),
  }

  function showFieldErrors(errors: FieldErrors) {
    // Vẽ ngay để ô đã trỏ tới câu lỗi (aria-describedby) khi nhận focus, trình đọc màn hình đọc kèm lỗi
    flushSync(() => {
      setFieldErrors(errors)
    })
    const firstInvalid = fieldOrder.find((field) => errors[field] !== undefined)
    if (firstInvalid) {
      inputRefs[firstInvalid].current?.focus()
    }
  }

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')

    const errors = validate(values)
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    setIsSubmitting(true)
    try {
      await authApi.changePassword(values.currentPassword, values.newPassword)
      endAfterPasswordChange()
    } catch (error) {
      setIsSubmitting(false)
      const field = error instanceof ApiError ? fieldByErrorCode[error.code] : undefined
      if (field) {
        showFieldErrors({ [field]: errorMessageOf(error) })
        return
      }
      setFormError(errorMessageOf(error))
    }
  }

  function renderPasswordField(field: PasswordField, label: string, hint?: string) {
    const id = `change-password-${field}`
    return (
      <RequiredField id={id} label={label} hint={hint} error={fieldErrors[field]}>
        {(describedBy) => (
          <PasswordInput
            ref={inputRefs[field]}
            id={id}
            value={values[field]}
            onChange={(value) => {
              setValues((current) => ({ ...current, [field]: value }))
            }}
            autoComplete={field === 'currentPassword' ? 'current-password' : 'new-password'}
            describedBy={describedBy}
            isInvalid={fieldErrors[field] !== undefined}
          />
        )}
      </RequiredField>
    )
  }

  return (
    <>
      <PageHeading title="Đổi mật khẩu" />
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
        {renderPasswordField('currentPassword', 'Mật khẩu hiện tại')}
        {renderPasswordField('newPassword', 'Mật khẩu mới', 'Ít nhất 8 ký tự')}
        {renderPasswordField('confirmPassword', 'Nhập lại mật khẩu mới')}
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

function validate(values: Record<PasswordField, string>): FieldErrors {
  const errors: FieldErrors = {}
  if (values.currentPassword === '') {
    errors.currentPassword = 'Nhập mật khẩu hiện tại'
  }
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
