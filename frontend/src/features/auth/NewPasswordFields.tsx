import { RequiredField } from '../../shared/form/RequiredField'
import type { FieldErrors } from '../../shared/form/useFieldErrors'
import { confirmLabelOf, type NewPasswordField, type NewPasswordValues } from './newPassword'
import { PasswordInput } from './PasswordInput'

interface NewPasswordFieldsProps {
  idPrefix: string
  /** Tên ô trên màn, ví dụ "Mật khẩu mới"; ô thứ hai là "Nhập lại …". */
  label: string
  values: NewPasswordValues
  errors: FieldErrors<NewPasswordField>
  onChange: (values: NewPasswordValues) => void
  inputRef: (field: NewPasswordField) => (element: HTMLElement | null) => void
}

/**
 * Mật khẩu mới gõ hai lần (đổi mật khẩu F01, thêm người dùng và đặt lại mật khẩu ở M20, T30).
 * Độ dài do máy chủ kiểm tra; React chỉ ghi gợi ý và so hai lần nhập.
 */
export function NewPasswordFields({
  idPrefix,
  label,
  values,
  errors,
  onChange,
  inputRef,
}: NewPasswordFieldsProps) {
  function renderField(field: NewPasswordField, fieldLabel: string, hint?: string) {
    const id = `${idPrefix}-${field}`
    return (
      <RequiredField id={id} label={fieldLabel} hint={hint} error={errors[field]}>
        {(describedBy) => (
          <PasswordInput
            ref={inputRef(field)}
            id={id}
            value={values[field]}
            onChange={(value) => {
              onChange({ ...values, [field]: value })
            }}
            autoComplete="new-password"
            describedBy={describedBy}
            isInvalid={errors[field] !== undefined}
          />
        )}
      </RequiredField>
    )
  }

  return (
    <>
      {renderField('newPassword', label, 'Ít nhất 8 ký tự')}
      {renderField('confirmPassword', confirmLabelOf(label))}
    </>
  )
}
