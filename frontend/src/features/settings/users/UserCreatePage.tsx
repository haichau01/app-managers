import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import { PasswordInput } from '../../auth/PasswordInput'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { UserProfileFields, type ProfileValues } from './UserProfileFields'
import { usersApi, type NewUser } from './usersApi'
import { useRefreshUsers } from './useUsers'

type CreateField = 'lastName' | 'firstName' | 'username' | 'password' | 'confirmPassword'

const fieldOrder: readonly CreateField[] = [
  'lastName',
  'firstName',
  'username',
  'password',
  'confirmPassword',
]

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (.claude/glossary.md)
const fieldErrorByCode: Readonly<Record<string, { field: CreateField; message: string }>> = {
  INVALID_NAME: { field: 'firstName', message: 'Nhập tên, tối đa 50 ký tự' },
  INVALID_USERNAME: {
    field: 'username',
    message: 'Tên đăng nhập 4–30 ký tự, chỉ gồm chữ không dấu, số và . _ -',
  },
  USERNAME_TAKEN: { field: 'username', message: 'Tên đăng nhập này đã có người dùng' },
  PASSWORD_TOO_SHORT: { field: 'password', message: 'Mật khẩu phải có ít nhất 8 ký tự' },
  PASSWORD_TOO_LONG: { field: 'password', message: 'Mật khẩu chỉ được tối đa 128 ký tự' },
}

/** M20: thêm người dùng (F37). Kiểm tra tên đăng nhập, độ dài mật khẩu ở máy chủ; React chỉ ghi gợi ý. */
export function UserCreatePage() {
  const navigate = useNavigate()
  const refreshUsers = useRefreshUsers()
  // Phần lớn người thêm mới là thu ngân, nên chọn sẵn; chủ tiệm vẫn đổi được
  const [profile, setProfile] = useState<ProfileValues>({
    lastName: '',
    firstName: '',
    role: 'CASHIER',
  })
  const [account, setAccount] = useState({ username: '', password: '', confirmPassword: '' })
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')

  const create = useMutation({
    mutationFn: (user: NewUser) => usersApi.create(user),
    onSuccess: async () => {
      await refreshUsers()
      await navigate('..', { relative: 'path' })
    },
    onError: (error) => {
      const fieldError = error instanceof ApiError ? fieldErrorByCode[error.code] : undefined
      if (fieldError) {
        showFieldErrors({ [fieldError.field]: fieldError.message })
        return
      }
      setFormError(errorMessageOf(error))
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')

    const errors = validate(profile, account)
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    create.mutate({
      username: account.username,
      lastName: emptyToNull(profile.lastName),
      firstName: profile.firstName,
      password: account.password,
      role: profile.role,
    })
  }

  function renderPasswordField(
    field: 'password' | 'confirmPassword',
    label: string,
    hint?: string,
  ) {
    const id = `new-user-${field}`
    return (
      <RequiredField id={id} label={label} hint={hint} error={fieldErrors[field]}>
        {(describedBy) => (
          <PasswordInput
            ref={inputRef(field)}
            id={id}
            value={account[field]}
            onChange={(value) => {
              setAccount((current) => ({ ...current, [field]: value }))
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
    <>
      <PageHeading title="Thêm người dùng" />
      <form className="form" noValidate onSubmit={handleSubmit}>
        <UserProfileFields
          idPrefix="new-user"
          values={profile}
          errors={fieldErrors}
          onChange={setProfile}
          inputRef={inputRef}
        />
        <RequiredField
          id="new-user-username"
          label="Tên đăng nhập"
          hint="4–30 ký tự, chữ không dấu, số và . _ -. Không đổi được sau khi tạo"
          error={fieldErrors.username}
        >
          {(describedBy) => (
            <input
              ref={inputRef('username')}
              id="new-user-username"
              className="text-input"
              type="text"
              value={account.username}
              maxLength={30}
              autoComplete="off"
              autoCapitalize="none"
              autoCorrect="off"
              spellCheck={false}
              aria-describedby={describedBy}
              aria-invalid={fieldErrors.username !== undefined}
              onChange={(event) => {
                const { value } = event.target
                setAccount((current) => ({ ...current, username: value }))
              }}
            />
          )}
        </RequiredField>
        {renderPasswordField('password', 'Mật khẩu', 'Ít nhất 8 ký tự')}
        {renderPasswordField('confirmPassword', 'Nhập lại mật khẩu')}
        <p className="form-error" role="alert">
          {formError}
        </p>
        <button type="submit" className="button-primary full-width" disabled={create.isPending}>
          {create.isPending ? 'Đang thêm…' : 'Thêm người dùng'}
        </button>
      </form>
    </>
  )
}

function validate(
  profile: ProfileValues,
  account: { username: string; password: string; confirmPassword: string },
): FieldErrors<CreateField> {
  const errors: FieldErrors<CreateField> = {}
  if (profile.firstName.trim() === '') {
    errors.firstName = 'Nhập tên'
  }
  if (account.username.trim() === '') {
    errors.username = 'Nhập tên đăng nhập'
  }
  if (account.password === '') {
    errors.password = 'Nhập mật khẩu'
  }
  if (account.confirmPassword === '') {
    errors.confirmPassword = 'Nhập lại mật khẩu'
  } else if (account.confirmPassword !== account.password) {
    errors.confirmPassword = 'Hai lần nhập mật khẩu chưa giống nhau'
  }
  return errors
}
