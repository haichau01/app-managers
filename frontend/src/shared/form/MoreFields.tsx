import { useState, type ReactNode } from 'react'
import './MoreFields.css'

interface MoreFieldsProps {
  /** Nói bên trong có gì, ví dụ "Số người, số xe". */
  label: string
  /** Có ô sai bên trong thì luôn mở, để thấy câu lỗi và đưa focus vào được. */
  hasError?: boolean
  isInitiallyOpen?: boolean
  children: ReactNode
}

/** Các ô ít khi phải sửa, đã điền sẵn: thu gọn để form ngắn trên điện thoại. */
export function MoreFields({
  label,
  hasError = false,
  isInitiallyOpen = false,
  children,
}: MoreFieldsProps) {
  const [isOpen, setIsOpen] = useState(isInitiallyOpen)
  return (
    <details
      className="more-fields"
      open={isOpen || hasError}
      onToggle={(event) => {
        setIsOpen(event.currentTarget.open)
      }}
    >
      <summary>{label}</summary>
      <div className="more-fields-content">{children}</div>
    </details>
  )
}
