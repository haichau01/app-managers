import type { ReactNode } from 'react'

interface RequiredFieldProps {
  id: string
  label: string
  hint?: string
  error?: string
  /** Vẽ ô nhập; nhận id của gợi ý và lỗi để gắn vào `aria-describedby`. */
  children: (describedBy: string | undefined) => ReactNode
}

/** Ô bắt buộc: nhãn có * đỏ (mục 8.3), gợi ý và lỗi ngay dưới ô, trình đọc màn hình đọc kèm ô. */
export function RequiredField({ id, label, hint, error, children }: RequiredFieldProps) {
  const hintId = `${id}-hint`
  const errorId = `${id}-error`
  const describedIds = [hint && hintId, error && errorId].filter(Boolean)
  const describedBy = describedIds.length > 0 ? describedIds.join(' ') : undefined

  return (
    <div className="field">
      <label className="field-label" htmlFor={id}>
        {label}{' '}
        <span className="required-mark" aria-hidden="true">
          *
        </span>
      </label>
      {children(describedBy)}
      {hint && (
        <p id={hintId} className="note">
          {hint}
        </p>
      )}
      {error && (
        <p id={errorId} className="field-error">
          {error}
        </p>
      )}
    </div>
  )
}
