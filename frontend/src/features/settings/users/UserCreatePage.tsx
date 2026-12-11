import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { useNavigate } from 'react-router'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageForCode, errorMessageOf } from '../../../shared/api/errorMessages'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import {
  emptyNewPassword,
  newPasswordErrorCodes,
  validateNewPassword,
  type NewPasswordField,
  type NewPasswordValues,
} from '../../auth/newPassword'
import { NewPasswordFields } from '../../auth/NewPasswordFields'
import { useSession } from '../../auth/session'
import { rolesCreatableBy } from '../../auth/userRole'
import { type NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { UserProfileFields, type ProfileField, type ProfileValues } from './UserProfileFields'
import { usersApi, type NewUser } from './usersApi'
import { useRefreshUsers } from './useUsers'

type CreateField = ProfileField | 'username' | NewPasswordField

const fieldOrder: readonly CreateField[] = [
  'lastName',
  'firstName',
  'username',
  'newPassword',
  'confirmPassword',
]

const passwordLabel = 'Mật khẩu'

const createdNotice = 'Đã thêm người dùng.'

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (.claude/glossary.md)
const fieldErrorByCode: Readonly<Record<string, { field: CreateField; message: string }>> = {
  INVALID_NAME: { field: 'firstName', message: 'Nhập tên, tối đa 50 ký tự' },
  INVALID_USERNAME: {
    field: 'username',
    message: 'Tên đăng nhập 4–30 ký tự, chỉ gồm chữ không dấu, số và . _ -',
  },
  USERNAME_TAKEN: { field: 'username', message: 'Tên đăng nhập này đã có người dùng' },
}

/** M20: thêm người dùng (F37). Kiểm tra tên đăng nhập, độ dài mật khẩu ở máy chủ; React chỉ ghi gợi ý. */
export function UserCreatePage() {
  const navigate = useNavigate()
  const refreshUsers = useRefreshUsers()
  const { user: signedInUser } = useSession()
  // Phần lớn người thêm mới là thu ngân, nên chọn sẵn; chủ tiệm chỉ tạo mới được thu ngân (bảng 2.2)
  const [profile, setProfile] = useState<ProfileValues>({
    lastName: '',
    firstName: '',
    role: 'CASHIER',
  })
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState<NewPasswordValues>(emptyNewPassword)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')

  const create = useMutation({
    mutationFn: (user: NewUser) => usersApi.create(user),
    onSuccess: async (userId) => {
      await refreshUsers()
      // Sang trang của người vừa thêm: thấy ngay đã thêm đúng, sửa hay khoá được ngay
      await navigate(`../${String(userId)}`, {
        relative: 'path',
        state: { notice: createdNotice } satisfies NoticeState,
      })
    },
    onError: (error) => {
      if (!(error instanceof ApiError)) {
        setFormError(errorMessageOf(error))
        return
      }
      if (newPasswordErrorCodes.includes(error.code)) {
        showFieldErrors({ newPassword: errorMessageForCode(error.code) })
        return
      }
      const fieldError = fieldErrorByCode[error.code]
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

    const errors: FieldErrors<CreateField> = {
      ...(profile.firstName.trim() === '' ? { firstName: 'Nhập tên' } : {}),
      ...(username.trim() === '' ? { username: 'Nhập tên đăng nhập' } : {}),
      ...validateNewPassword(password, passwordLabel),
    }
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    create.mutate({
      username,
      lastName: emptyToNull(profile.lastName),
      firstName: profile.firstName,
      password: password.newPassword,
      role: profile.role,
    })
  }

  return (
    <>
      <BreadcrumbHeading to=".." parentLabel="Người dùng" title="Thêm người dùng" />
      <form className="form" noValidate onSubmit={handleSubmit}>
        <UserProfileFields
          idPrefix="new-user"
          values={profile}
          errors={fieldErrors}
          onChange={setProfile}
          inputRef={inputRef}
          roles={rolesCreatableBy(signedInUser.role)}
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
              value={username}
              maxLength={30}
              autoComplete="off"
              autoCapitalize="none"
              autoCorrect="off"
              spellCheck={false}
              aria-describedby={describedBy}
              aria-required="true"
              aria-invalid={fieldErrors.username !== undefined}
              onChange={(event) => {
                setUsername(event.target.value)
              }}
            />
          )}
        </RequiredField>
        <NewPasswordFields
          idPrefix="new-user"
          label={passwordLabel}
          values={password}
          errors={fieldErrors}
          onChange={setPassword}
          inputRef={inputRef}
        />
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
