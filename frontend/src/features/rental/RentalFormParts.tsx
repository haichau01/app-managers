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
}

/** Cuối mọi form phòng trọ: câu lỗi và nút lưu. Phòng trọ không ghi được khi mất mạng (kế hoạch phòng trọ, mục 5). */
export function SubmitArea({ label, isPending, error, isReadOnly = false }: SubmitAreaProps) {
  const isOnline = useOnlineStatus()

  return (
    <>
      <p className="form-error" role="alert">
        {error && errorMessageOf(error)}
      </p>
      <OfflineSaveNote isOnline={isOnline} />
      <button
        type="submit"
        className="button-primary full-width"
        disabled={isPending || isReadOnly || !isOnline}
      >
        {isPending ? 'Đang lưu...' : label}
      </button>
    </>
  )
}

interface ChoiceFieldProps<TValue extends string> {
  name: string
  legend: string
  choices: readonly { readonly value: TValue; readonly label: string }[]
  value: TValue
  onChange: (value: TValue) => void
}

/** Vài lựa chọn loại trừ nhau, mỗi lựa chọn một dòng bấm được cao 48 px (8.3). */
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
          <option value="">Chọn khu</option>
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
