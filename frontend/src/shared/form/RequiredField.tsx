import type { ReactNode } from 'react'
import { FieldLayout } from './FieldLayout'

interface RequiredFieldProps {
  id: string
  label: string
  hint?: string
  error?: string
  /** Vẽ ô nhập; nhận id của gợi ý và lỗi để gắn vào `aria-describedby`. */
  children: (describedBy: string | undefined) => ReactNode
}

/** Ô bắt buộc: nhãn có * đỏ (mục 8.3), gợi ý và lỗi ngay dưới ô, trình đọc màn hình đọc kèm ô. */
export function RequiredField({ label, ...props }: RequiredFieldProps) {
  return (
    <FieldLayout
      {...props}
      label={
        <>
          {label}{' '}
          <span className="required-mark" aria-hidden="true">
            *
          </span>
        </>
      }
    />
  )
}
