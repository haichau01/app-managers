import { useState } from 'react'
import { OptionalField } from '../../../shared/form/OptionalField'
import { maskIdNumber } from './tenantLabels'

interface IdNumberFieldProps {
  value: string
  /** Số đã có ở máy chủ thì che lại, bấm Hiện mới thấy và sửa được. */
  isSaved: boolean
  error: string | undefined
  inputRef: (element: HTMLElement | null) => void
  onChange: (idNumber: string) => void
}

/** Ô số CCCD của PM06. */
export function IdNumberField({ value, isSaved, error, inputRef, onChange }: IdNumberFieldProps) {
  const [isShown, setIsShown] = useState(!isSaved)
  // Máy chủ báo số sai thì phải thấy số để sửa
  const isMasked = !isShown && error === undefined

  return (
    <OptionalField id="tenant-id-number" label="Số CCCD" error={error}>
      {(describedBy) => (
        <span className="input-with-unit id-number">
          <input
            ref={inputRef}
            id="tenant-id-number"
            className="text-input"
            type="text"
            inputMode="numeric"
            autoComplete="off"
            readOnly={isMasked}
            value={isMasked ? maskIdNumber(value) : value}
            aria-describedby={describedBy}
            aria-invalid={error !== undefined}
            onChange={(event) => {
              onChange(event.target.value)
            }}
          />
          {isSaved && (
            <button
              type="button"
              className="id-number-toggle"
              aria-label={isMasked ? 'Hiện số CCCD' : 'Che số CCCD'}
              onClick={() => {
                setIsShown(isMasked)
              }}
            >
              {isMasked ? 'Hiện' : 'Che'}
            </button>
          )}
        </span>
      )}
    </OptionalField>
  )
}
