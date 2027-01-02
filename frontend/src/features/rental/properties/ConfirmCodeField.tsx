interface ConfirmCodeFieldProps {
  code: string
  value: string
  onChange: (value: string) => void
}

/** Ô gõ lại mã nhà trọ trước khi xoá (PF25); máy chủ kiểm tra. */
export function ConfirmCodeField({ code, value, onChange }: ConfirmCodeFieldProps) {
  return (
    <label className="field">
      <span className="field-label">Gõ mã {code} để xác nhận</span>
      <input
        className="text-input"
        value={value}
        autoComplete="off"
        autoCapitalize="characters"
        onChange={(event) => {
          onChange(event.target.value)
        }}
      />
    </label>
  )
}
