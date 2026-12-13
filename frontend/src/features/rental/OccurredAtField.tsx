import { OptionalField } from '../../shared/form/OptionalField'
import { vietnamDateTimeInputOf } from '../../shared/format/dateTime'

interface OccurredAtFieldProps {
  id: string
  value: string
  error: string | undefined
  inputRef: (element: HTMLElement | null) => void
  onChange: (occurredAt: string) => void
}

/** Giờ thu, chi tiền của một phiếu, ghi lùi ngày được (17.5 quy tắc 14, 16; PM12). Kiểm tra ở `occurredAtErrorOf`. */
export function OccurredAtField({ id, value, error, inputRef, onChange }: OccurredAtFieldProps) {
  return (
    <OptionalField
      id={id}
      label="Thời gian"
      hint="Để trống là bây giờ. Chọn ngày trước để ghi lùi ngày."
      error={error}
    >
      {(describedBy) => (
        <input
          ref={inputRef}
          id={id}
          className="text-input"
          type="datetime-local"
          max={vietnamDateTimeInputOf(new Date())}
          value={value}
          aria-describedby={describedBy}
          aria-invalid={error !== undefined}
          onChange={(event) => {
            onChange(event.target.value)
          }}
        />
      )}
    </OptionalField>
  )
}
