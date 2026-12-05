import type { ReactNode } from 'react'
import { FieldLayout } from './FieldLayout'

interface OptionalFieldProps {
  id: string
  label: string
  hint?: string
  error?: string
  /** Vẽ ô nhập; nhận id của gợi ý và lỗi để gắn vào `aria-describedby`. */
  children: (describedBy: string | undefined) => ReactNode
}

/** Ô không bắt buộc: nhãn không có * (mục 8.3). */
export function OptionalField(props: OptionalFieldProps) {
  return <FieldLayout {...props} />
}
