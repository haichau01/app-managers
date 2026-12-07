import { useState, type Ref } from 'react'
import { StrokeIcon } from '../../shared/icons/StrokeIcon'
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
        // Chỉ biểu tượng mắt; trình đọc màn hình đọc việc sẽ làm (C1 rà soát giao diện)
        aria-label={isVisible ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
        aria-controls={id}
        onClick={() => {
          setIsVisible((current) => !current)
        }}
      >
        {isVisible ? <EyeOffIcon /> : <EyeIcon />}
      </button>
    </div>
  )
}

function EyeIcon() {
  return (
    <StrokeIcon>
      <path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z" />
      <circle cx="12" cy="12" r="3" />
    </StrokeIcon>
  )
}

function EyeOffIcon() {
  return (
    <StrokeIcon>
      <path d="M2 12s3.6-7 10-7c2 0 3.7.7 5.1 1.6M22 12s-3.6 7-10 7c-2 0-3.7-.7-5.1-1.6" />
      <path d="M9.9 9.9a3 3 0 0 0 4.2 4.2" />
      <path d="M3 3l18 18" />
    </StrokeIcon>
  )
}
