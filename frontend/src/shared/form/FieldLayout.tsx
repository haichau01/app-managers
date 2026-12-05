import type { ReactNode } from 'react'

interface FieldLayoutProps {
  id: string
  label: ReactNode
  hint?: string
  error?: string
  children: (describedBy: string | undefined) => ReactNode
}

/** Khung chung của một ô: nhãn, ô nhập, gợi ý và lỗi ngay dưới ô; trình đọc màn hình đọc gợi ý, lỗi kèm ô. */
export function FieldLayout({ id, label, hint, error, children }: FieldLayoutProps) {
  const hintId = `${id}-hint`
  const errorId = `${id}-error`
  const describedIds = [hint && hintId, error && errorId].filter(Boolean)
  const describedBy = describedIds.length > 0 ? describedIds.join(' ') : undefined

  return (
    <div className="field">
      <label className="field-label" htmlFor={id}>
        {label}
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
