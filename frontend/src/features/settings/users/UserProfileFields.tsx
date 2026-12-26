import type { UserRole } from '../../auth/userRole'
import type { FieldErrors } from '../../../shared/form/useFieldErrors'
import { roleHints, roleLabels } from './userLabels'
import { UserNameFields, type NameValues, type ProfileField } from './UserNameFields'

export interface ProfileValues extends NameValues {
  role: UserRole
}

interface UserProfileFieldsProps {
  idPrefix: string
  values: ProfileValues
  errors: FieldErrors<ProfileField>
  onChange: (values: ProfileValues) => void
  inputRef: (field: ProfileField) => (element: HTMLElement | null) => void
  /** Vai trò chọn được (bảng 2.2): thêm mới theo người đang dùng, sửa thì mọi tài khoản của tiệm. */
  roles: readonly UserRole[]
  /** Chủ tiệm không đổi được vai trò (bảng 2.2). Có thì ô vai trò chỉ để xem, kèm câu giải thích. */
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
  return (
    <>
      <UserNameFields
        idPrefix={idPrefix}
        values={values}
        errors={errors}
        onChange={(names) => {
          onChange({ ...values, ...names })
        }}
        inputRef={inputRef}
      />
      <fieldset
        className="role-field"
        aria-describedby={roleLockedReason ? `${idPrefix}-role-note` : undefined}
      >
        <legend className="field-label">Vai trò</legend>
        {roles.map((role) => (
          <div key={role}>
            <label className="role-option">
              <input
                type="radio"
                name={`${idPrefix}-role`}
                value={role}
                checked={values.role === role}
                disabled={roleLockedReason !== undefined}
                aria-describedby={`${idPrefix}-role-${role}`}
                onChange={() => {
                  onChange({ ...values, role })
                }}
              />
              {roleLabels[role]}
            </label>
            <p id={`${idPrefix}-role-${role}`} className="note role-hint">
              {roleHints[role]}
            </p>
          </div>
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
