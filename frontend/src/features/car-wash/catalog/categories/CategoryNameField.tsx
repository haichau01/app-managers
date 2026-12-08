import { RequiredField } from '../../../../shared/form/RequiredField'

// mục 9.3, thu_muc.ten
const maxNameLength = 50

interface CategoryNameFieldProps {
  id: string
  value: string
  error?: string
  inputRef: (element: HTMLElement | null) => void
  onChange: (name: string) => void
}

/** Tên danh mục: 1–50 ký tự, không trùng danh mục cùng cha (M10). Máy chủ kiểm tra trùng tên. */
export function CategoryNameField({
  id,
  value,
  error,
  inputRef,
  onChange,
}: CategoryNameFieldProps) {
  return (
    <RequiredField
      id={id}
      label="Tên danh mục"
      hint="Tối đa 50 ký tự, không trùng danh mục khác cùng danh mục cha"
      error={error}
    >
      {(describedBy) => (
        <input
          ref={inputRef}
          id={id}
          className="text-input"
          type="text"
          value={value}
          maxLength={maxNameLength}
          autoComplete="off"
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
