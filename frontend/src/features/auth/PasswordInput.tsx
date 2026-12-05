import { useState, type Ref } from 'react'
import './PasswordInput.css'

interface PasswordInputProps {
  ref?: Ref<HTMLInputElement>
  id: string
  value: string
  onChange: (value: string) => void
  autoComplete: 'current-password' | 'new-password'
  /** id của dòng báo lỗi hoặc gợi ý để trình đọc màn hình đọc kèm ô. */
  describedBy?: string
  isInvalid: boolean
}

/** Ô mật khẩu có nút hiện/ẩn (M01): người dùng xem lại được chữ đã gõ trên điện thoại. */
export function PasswordInput({
  ref,
  id,
  value,
  onChange,
  autoComplete,
  describedBy,
  isInvalid,
}: PasswordInputProps) {
  const [isVisible, setIsVisible] = useState(false)

  return (
    <div className="password-input">
      <input
        ref={ref}
        id={id}
        className="text-input"
        type={isVisible ? 'text' : 'password'}
        value={value}
        onChange={(event) => {
          onChange(event.target.value)
        }}
        autoComplete={autoComplete}
        autoCapitalize="none"
        autoCorrect="off"
        spellCheck={false}
        aria-required="true"
        aria-invalid={isInvalid}
        aria-describedby={describedBy}
      />
      <button
        type="button"
        className="password-toggle"
        // Đọc đủ việc sẽ làm; chữ hiện ngắn cho vừa trong ô
        aria-label={isVisible ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
        aria-controls={id}
        onClick={() => {
          setIsVisible((current) => !current)
        }}
      >
        {isVisible ? 'Ẩn' : 'Hiện'}
      </button>
    </div>
  )
}
