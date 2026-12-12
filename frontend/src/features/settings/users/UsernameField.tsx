import { RequiredField } from '../../../shared/form/RequiredField'

interface UsernameFieldProps {
  id: string
  value: string
  error?: string
  inputRef: (element: HTMLElement | null) => void
  onChange: (username: string) => void
}

/** Ô tên đăng nhập khi thêm tài khoản (M20, PM14). Máy chủ kiểm tra; React chỉ ghi gợi ý. */
export function UsernameField({ id, value, error, inputRef, onChange }: UsernameFieldProps) {
  return (
    <RequiredField
      id={id}
      label="Tên đăng nhập"
      hint="4–30 ký tự, chữ không dấu, số và . _ -. Không đổi được sau khi tạo"
      error={error}
    >
      {(describedBy) => (
        <input
          ref={inputRef}
          id={id}
          className="text-input"
          type="text"
          value={value}
          maxLength={30}
          autoComplete="off"
          autoCapitalize="none"
          autoCorrect="off"
          spellCheck={false}
          aria-describedby={describedBy}
          aria-required="true"
          aria-invalid={error !== undefined}
          onChange={(event) => {
            onChange(event.target.value)
          }}
        />
      )}
    </RequiredField>
  )
}
