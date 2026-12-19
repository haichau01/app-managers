import { scrollHorizontallyWithWheel } from '../../../../shared/scrollHorizontallyWithWheel'
import { useIsDesktop } from '../../../../shared/useIsDesktop'
import type { CategorySummary } from './categoriesApi'
import { categoryPathLabel, toCategoryRows } from './categoryTree'

interface CategoryFilterProps {
  categories: readonly CategorySummary[]
  selectedId: number | null
  onSelect: (categoryId: number | null) => void
}

/** Lọc theo danh mục: máy tính là một ô chọn cho gọn, điện thoại là hàng nút vuốt ngang. */
export function CategoryFilter(props: CategoryFilterProps) {
  return useIsDesktop() ? <CategorySelect {...props} /> : <CategoryTabs {...props} />
}

// Giá trị của lựa chọn "Tất cả danh mục"; select chỉ giữ chuỗi
const allCategoriesValue = ''

function CategorySelect({ categories, selectedId, onSelect }: CategoryFilterProps) {
  return (
    <select
      className="text-input"
      aria-label="Danh mục"
      value={selectedId === null ? allCategoriesValue : String(selectedId)}
      onChange={(event) => {
        const selected = event.target.value
        onSelect(selected === allCategoriesValue ? null : Number(selected))
      }}
    >
      <option value={allCategoriesValue}>Tất cả danh mục</option>
      {toCategoryRows(categories).map((row) => (
        <option key={row.category.id} value={String(row.category.id)}>
          {categoryPathLabel(row)}
        </option>
      ))}
    </select>
  )
}

/** Tab danh mục cấp 1; chọn danh mục có con thì hiện thêm hàng chọn danh mục con (F39). */
function CategoryTabs({ categories, selectedId, onSelect }: CategoryFilterProps) {
  const ordered = toCategoryRows(categories).map((row) => row.category)
  const parents = ordered.filter((category) => category.parentId === null)
  const selected = categories.find((category) => category.id === selectedId)
  const openParentId = selected?.parentId ?? selected?.id ?? null
  const children = ordered.filter(
    (category) => category.parentId !== null && category.parentId === openParentId,
  )

  return (
    <>
      <div
        ref={scrollHorizontallyWithWheel}
        className="filter-buttons filter-scroll"
        role="group"
        aria-label="Danh mục"
      >
        <FilterButton
          label="Tất cả"
          isPressed={selectedId === null}
          onClick={() => {
            onSelect(null)
          }}
        />
        {parents.map((parent) => (
          <FilterButton
            key={parent.id}
            label={parent.name}
            isPressed={openParentId === parent.id}
            onClick={() => {
              onSelect(parent.id)
            }}
          />
        ))}
      </div>
      {children.length > 0 && openParentId !== null && (
        <div
          ref={scrollHorizontallyWithWheel}
          className="filter-buttons filter-scroll"
          role="group"
          aria-label="Danh mục con"
        >
          <FilterButton
            label="Cả danh mục"
            isPressed={selectedId === openParentId}
            onClick={() => {
              onSelect(openParentId)
            }}
          />
          {children.map((child) => (
            <FilterButton
              key={child.id}
              label={child.name}
              isPressed={selectedId === child.id}
              onClick={() => {
                onSelect(child.id)
              }}
            />
          ))}
        </div>
      )}
    </>
  )
}

function FilterButton({
  label,
  isPressed,
  onClick,
}: {
  label: string
  isPressed: boolean
  onClick: () => void
}) {
  return (
    <button type="button" className="filter-button" aria-pressed={isPressed} onClick={onClick}>
      {label}
    </button>
  )
}
