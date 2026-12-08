import { FieldLayout } from '../../../../shared/form/FieldLayout'
import type { CategorySummary } from './categoriesApi'

// Giá trị của lựa chọn "không có danh mục cha"; select chỉ giữ chuỗi
const noParentValue = ''

interface ParentCategoryFieldProps {
  id: string
  /** Chỉ danh mục cấp 1 (F39), xem parentChoices. */
  choices: readonly CategorySummary[]
  value: number | null
  error?: string
  inputRef: (element: HTMLElement | null) => void
  onChange: (parentId: number | null) => void
}

/** Chọn danh mục cha; để "Không có" là danh mục cấp 1, hiện thành tab ở màn bán hàng. */
export function ParentCategoryField({
  id,
  choices,
  value,
  error,
  inputRef,
  onChange,
}: ParentCategoryFieldProps) {
  return (
    <FieldLayout
      id={id}
      label="Danh mục cha"
      hint="Chỉ có 2 cấp: danh mục con không chứa danh mục khác"
      error={error}
    >
      {(describedBy) => (
        <select
          ref={inputRef}
          id={id}
          className="text-input"
          value={value === null ? noParentValue : String(value)}
          aria-describedby={describedBy}
          aria-invalid={error !== undefined}
          onChange={(event) => {
            const selected = event.target.value
            onChange(selected === noParentValue ? null : Number(selected))
          }}
        >
          <option value={noParentValue}>Không có, là danh mục cấp 1</option>
          {choices.map((choice) => (
            <option key={choice.id} value={String(choice.id)}>
              {choice.name}
            </option>
          ))}
        </select>
      )}
    </FieldLayout>
  )
}
