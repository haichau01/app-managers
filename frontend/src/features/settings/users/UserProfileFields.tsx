import type { UserRole } from '../../auth/userRole'
import { OptionalField } from '../../../shared/form/OptionalField'
import type { FieldErrors } from '../../../shared/form/useFieldErrors'
import { RequiredField } from '../../../shared/form/RequiredField'
import { roleLabels } from './userLabels'

// Mục 9.3 (1.15): mỗi ô họ, tên tối đa 50 ký tự; ô dừng ở đó để người dùng không gõ thừa
const maxNameLength = 50

export interface ProfileValues {
  lastName: string
  firstName: string
  role: UserRole
}

export type ProfileField = 'lastName' | 'firstName'

interface UserProfileFieldsProps {
  idPrefix: string
  values: ProfileValues
  errors: FieldErrors<ProfileField>
  onChange: (values: ProfileValues) => void
  inputRef: (field: ProfileField) => (element: HTMLElement | null) => void
  /** Vai trò chọn được (bảng 2.2): thêm mới theo người đang dùng, sửa thì mọi tài khoản của tiệm. */
  roles: readonly UserRole[]
  /** T29: chủ tiệm không tự đổi vai trò của mình. Có thì ô vai trò chỉ để xem, kèm câu giải thích. */
  roleLockedReason?: string
}

/** Họ và tên đệm, Tên (M20, 1.15) và Vai trò: dùng chung cho thêm và sửa người dùng. */
export function UserProfileFields({
  idPrefix,
  values,
  errors,
  onChange,
  inputRef,
  roles,
  roleLockedReason,
}: UserProfileFieldsProps) {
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
      <fieldset
        className="role-field"
        aria-describedby={roleLockedReason ? `${idPrefix}-role-note` : undefined}
      >
        <legend className="field-label">Vai trò</legend>
        {roles.map((role) => (
          <label key={role} className="role-option">
            <input
              type="radio"
              name={`${idPrefix}-role`}
              value={role}
              checked={values.role === role}
              disabled={roleLockedReason !== undefined}
              onChange={() => {
                onChange({ ...values, role })
              }}
            />
            {roleLabels[role]}
          </label>
        ))}
        {roleLockedReason && (
          <p id={`${idPrefix}-role-note`} className="note">
            {roleLockedReason}
          </p>
        )}
      </fieldset>
    </>
  )
}
