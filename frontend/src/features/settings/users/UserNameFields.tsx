import { OptionalField } from '../../../shared/form/OptionalField'
import { RequiredField } from '../../../shared/form/RequiredField'
import type { FieldErrors } from '../../../shared/form/useFieldErrors'

// Mục 9.3 (1.15): mỗi ô họ, tên tối đa 50 ký tự; ô dừng ở đó để người dùng không gõ thừa
const maxNameLength = 50

export type ProfileField = 'lastName' | 'firstName'

export type NameValues = Record<ProfileField, string>

interface UserNameFieldsProps {
  idPrefix: string
  values: NameValues
  errors: FieldErrors<ProfileField>
  onChange: (values: NameValues) => void
  inputRef: (field: ProfileField) => (element: HTMLElement | null) => void
}

/** Họ và tên đệm, Tên (1.15): dùng chung cho người dùng của tiệm (M20) và quản lý khu (PM14). */
export function UserNameFields({
  idPrefix,
  values,
  errors,
  onChange,
  inputRef,
}: UserNameFieldsProps) {
  function renderNameInput(field: ProfileField, describedBy: string | undefined) {
    return (
      <input
        ref={inputRef(field)}
        id={`${idPrefix}-${field}`}
        className="text-input"
        type="text"
        value={values[field]}
        maxLength={maxNameLength}
        autoComplete="off"
        aria-describedby={describedBy}
        // Dấu * của nhãn bị ẩn với trình đọc màn hình; ô Tên bắt buộc thì báo bằng thuộc tính này
        aria-required={field === 'firstName'}
        aria-invalid={errors[field] !== undefined}
        onChange={(event) => {
          onChange({ ...values, [field]: event.target.value })
        }}
      />
    )
  }

  return (
    <>
      <OptionalField
        id={`${idPrefix}-lastName`}
        label="Họ và tên đệm"
        hint="Ví dụ: Nguyễn Văn"
        error={errors.lastName}
      >
        {(describedBy) => renderNameInput('lastName', describedBy)}
      </OptionalField>
      <RequiredField
        id={`${idPrefix}-firstName`}
        label="Tên"
        hint="Ví dụ: Lan"
        error={errors.firstName}
      >
        {(describedBy) => renderNameInput('firstName', describedBy)}
      </RequiredField>
    </>
  )
}
