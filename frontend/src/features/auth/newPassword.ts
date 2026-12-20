import type { FieldErrors } from '../../shared/form/useFieldErrors'

export type NewPasswordField = 'newPassword' | 'confirmPassword'

export type NewPasswordValues = Record<NewPasswordField, string>

export const emptyNewPassword: NewPasswordValues = { newPassword: '', confirmPassword: '' }

/** Mã lỗi máy chủ về độ dài mật khẩu mới (docs/design/glossary.md): báo dưới ô mật khẩu mới. */
export const newPasswordErrorCodes: readonly string[] = ['PASSWORD_TOO_SHORT', 'PASSWORD_TOO_LONG']

/** Tên ô thứ hai: "Mật khẩu mới" thành "Nhập lại mật khẩu mới". */
export function confirmLabelOf(label: string): string {
  return `Nhập lại ${lowerFirst(label)}`
}

/** Ô trống và hai lần nhập không giống nhau; độ dài để máy chủ kiểm tra. */
export function validateNewPassword(
  values: NewPasswordValues,
  label: string,
): FieldErrors<NewPasswordField> {
  const name = lowerFirst(label)
  const errors: FieldErrors<NewPasswordField> = {}
  if (values.newPassword === '') {
    errors.newPassword = `Nhập ${name}`
  }
  if (values.confirmPassword === '') {
    errors.confirmPassword = confirmLabelOf(label)
  } else if (values.confirmPassword !== values.newPassword) {
    errors.confirmPassword = `Hai lần nhập ${name} chưa giống nhau`
  }
  return errors
}

function lowerFirst(text: string): string {
  return text.charAt(0).toLowerCase() + text.slice(1)
}
