import { scrollHorizontallyWithWheel } from '../../../../shared/scrollHorizontallyWithWheel'
import type { CategorySummary } from './categoriesApi'
import { toCategoryRows } from './categoryTree'

interface CategoryTabsProps {
  categories: readonly CategorySummary[]
  selectedId: number | null
  onSelect: (categoryId: number | null) => void
}

/** Tab danh mục cấp 1; chọn danh mục có con thì hiện thêm hàng chọn danh mục con (F39). */
export function CategoryTabs({ categories, selectedId, onSelect }: CategoryTabsProps) {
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
