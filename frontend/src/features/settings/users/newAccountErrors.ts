import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageForCode } from '../../../shared/api/errorMessages'
import type { FieldErrors } from '../../../shared/form/useFieldErrors'
import { newPasswordErrorCodes, type NewPasswordField } from '../../auth/newPassword'
import type { ProfileField } from './UserNameFields'

/** Các ô khi thêm tài khoản (M20, PM14). */
export type NewAccountField = ProfileField | 'username' | NewPasswordField

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (docs/design/glossary.md)
const fieldErrorByCode: Readonly<Record<string, FieldErrors<NewAccountField>>> = {
  INVALID_NAME: { firstName: 'Nhập tên, tối đa 50 ký tự' },
  INVALID_USERNAME: { username: 'Tên đăng nhập 4–30 ký tự, chỉ gồm chữ không dấu, số và . _ -' },
  USERNAME_TAKEN: { username: 'Tên đăng nhập này đã có người dùng' },
}

/** Lỗi dưới ô theo mã máy chủ trả; undefined khi lỗi không thuộc ô nào. */
export function newAccountFieldErrors(error: unknown): FieldErrors<NewAccountField> | undefined {
  if (!(error instanceof ApiError)) {
    return undefined
  }
  return newPasswordErrorCodes.includes(error.code)
    ? { newPassword: errorMessageForCode(error.code) }
    : fieldErrorByCode[error.code]
}
