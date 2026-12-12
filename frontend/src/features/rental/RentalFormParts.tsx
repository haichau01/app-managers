import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { errorMessageOf } from '../../shared/api/errorMessages'
import { RequiredField } from '../../shared/form/RequiredField'
import { OfflineSaveNote } from '../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../shared/network/useOnlineStatus'
import type { PropertyChoice } from './rentalApi'

interface SubmitAreaProps {
  label: string
  isPending: boolean
  /** Lỗi không thuộc ô nào; null khi không có. */
  error: Error | null
  /** Khu đang bảo trì mà người này chỉ xem được (mục 17.2). */
  isReadOnly?: boolean
  /** Form nằm ngoài nút lưu: `id` của form đó. */
  formId?: string
  /** Trang để về khi bỏ dở; chỉ máy tính có nút, điện thoại đã có mũi tên ở đầu trang. */
  cancelTo?: string
}

/** Cuối mọi form phòng trọ: câu lỗi và nút lưu. Phòng trọ không ghi được khi mất mạng (kế hoạch phòng trọ, mục 5). */
export function SubmitArea({
  label,
  isPending,
  error,
  isReadOnly = false,
  formId,
  cancelTo,
}: SubmitAreaProps) {
  const isOnline = useOnlineStatus()

  return (
    <div className="rental-submit">
      <p className="form-error" role="alert">
        {error && errorMessageOf(error)}
      </p>
      <OfflineSaveNote isOnline={isOnline} />
      {cancelTo !== undefined && (
        <Link className="button button-plain wide-only" to={cancelTo}>
          Huỷ
        </Link>
      )}
      <button
        type="submit"
        form={formId}
        className="button-primary"
        disabled={isPending || isReadOnly || !isOnline}
      >
        {isPending ? 'Đang lưu...' : label}
      </button>
    </div>
  )
}

interface ChoiceFieldProps<TValue extends string> {
  name: string
  legend: string
  choices: readonly { readonly value: TValue; readonly label: string }[]
  value: TValue
  onChange: (value: TValue) => void
}

/** Vài lựa chọn loại trừ nhau, mỗi lựa chọn một ô bấm được cao 48 px (8.3). */
export function ChoiceField<TValue extends string>({
  name,
  legend,
  choices,
  value,
  onChange,
}: ChoiceFieldProps<TValue>) {
  return (
    <fieldset className="rental-choices">
      <legend className="field-label">{legend}</legend>
      {choices.map((choice) => (
        <label key={choice.value} className="rental-choice">
          <input
            type="radio"
            name={name}
            value={choice.value}
            checked={choice.value === value}
            onChange={() => {
              onChange(choice.value)
            }}
          />
          {choice.label}
        </label>
      ))}
    </fieldset>
  )
}

/** Một nhóm ô của form, trong thẻ trắng có tên nhóm; máy tính xếp nhiều cột. */
export function FieldGroup({ legend, children }: { legend: string; children: ReactNode }) {
  return (
    <fieldset className="rental-group">
      <legend>{legend}</legend>
      <div className="rental-group-fields">{children}</div>
    </fieldset>
  )
}

interface PropertySelectProps {
  id: string
  label: string
  properties: readonly Pick<PropertyChoice, 'id' | 'name' | 'code'>[]
  /** Id khu dạng chữ; trống là chưa chọn. */
  value: string
  error?: string
  inputRef: (element: HTMLElement | null) => void
  onChange: (propertyId: string) => void
}

export function PropertySelect({
  id,
  label,
  properties,
  value,
  error,
  inputRef,
  onChange,
}: PropertySelectProps) {
  return (
    <RequiredField id={id} label={label} error={error}>
      {(describedBy) => (
        <select
          ref={inputRef}
          id={id}
          className="text-input"
          value={value}
          aria-describedby={describedBy}
          aria-required="true"
          aria-invalid={error !== undefined}
          onChange={(event) => {
            onChange(event.target.value)
          }}
        >
          <option value="">Chọn nhà trọ</option>
          {properties.map((property) => (
            <option key={property.id} value={String(property.id)}>
              {property.name} ({property.code})
            </option>
          ))}
        </select>
      )}
    </RequiredField>
  )
}
