import { useState } from 'react'
import { selectAllOnFocus } from './form/selectAllOnFocus'

interface PaginationProps {
  page: number
  pageSize: number
  totalItems: number
  /** Tên thứ đang đếm, như "hàng hoá", cho câu "Đang xem 1–50 trong 120 hàng hoá". */
  itemName: string
  onChange: (page: number) => void
}

/**
 * Chuyển trang danh sách: câu cho biết đang xem dòng nào, rồi các nút đầu, trước, ô nhập số trang, sau, cuối.
 * Một trang thì không hiện. Nút cao 48 px (8.3).
 */
export function Pagination({ page, pageSize, totalItems, itemName, onChange }: PaginationProps) {
  const totalPages = Math.ceil(totalItems / pageSize)
  if (totalPages <= 1) {
    return null
  }

  const isFirstPage = page <= 1
  const isLastPage = page >= totalPages
  const firstShown = (page - 1) * pageSize + 1
  const lastShown = Math.min(page * pageSize, totalItems)

  // Mũi tên chỉ để nhìn, trình đọc màn hình đọc chữ
  return (
    <nav className="pagination" aria-label="Chuyển trang">
      <p className="pagination-summary" aria-live="polite">
        Đang xem{' '}
        <strong>
          {firstShown}–{lastShown}
        </strong>{' '}
        trong <strong>{totalItems}</strong> {itemName}
      </p>
      <div className="pagination-controls">
        <div className="pagination-group">
          <button
            type="button"
            className="button pagination-button"
            disabled={isFirstPage}
            onClick={() => {
              onChange(1)
            }}
          >
            <span aria-hidden="true">«</span> Đầu
          </button>
          <button
            type="button"
            className="button pagination-button"
            disabled={isFirstPage}
            onClick={() => {
              onChange(page - 1)
            }}
          >
            <span aria-hidden="true">‹</span> Trước
          </button>
        </div>
        {/* key: đổi trang thì ô nhập hiện lại số trang mới */}
        <PageNumberInput key={page} page={page} totalPages={totalPages} onChange={onChange} />
        <div className="pagination-group">
          <button
            type="button"
            className="button pagination-button"
            disabled={isLastPage}
            onClick={() => {
              onChange(page + 1)
            }}
          >
            Sau <span aria-hidden="true">›</span>
          </button>
          <button
            type="button"
            className="button pagination-button"
            disabled={isLastPage}
            onClick={() => {
              onChange(totalPages)
            }}
          >
            Cuối <span aria-hidden="true">»</span>
          </button>
        </div>
      </div>
    </nav>
  )
}

interface PageNumberInputProps {
  page: number
  totalPages: number
  onChange: (page: number) => void
}

/** Gõ số trang rồi Enter hoặc bấm ra ngoài: nhanh hơn chọn trong danh sách dài khi có nhiều trang. */
function PageNumberInput({ page, totalPages, onChange }: PageNumberInputProps) {
  const [draft, setDraft] = useState(String(page))

  function goToTypedPage() {
    const typed = Number(draft)
    // Trống hoặc không phải số nguyên thì giữ trang đang xem
    if (draft.trim() === '' || !Number.isInteger(typed)) {
      setDraft(String(page))
      return
    }
    // Gõ quá giới hạn thì về trang gần nhất (gõ 99 khi có 7 trang là tới trang 7)
    const target = Math.min(Math.max(typed, 1), totalPages)
    setDraft(String(target))
    if (target !== page) {
      onChange(target)
    }
  }

  return (
    <form
      className="pagination-page"
      onSubmit={(event) => {
        event.preventDefault()
        goToTypedPage()
      }}
    >
      <label className="pagination-page-label">
        Trang
        <input
          className="text-input pagination-input"
          type="text"
          inputMode="numeric"
          autoComplete="off"
          value={draft}
          onFocus={selectAllOnFocus}
          onChange={(event) => {
            setDraft(event.target.value)
          }}
          onBlur={goToTypedPage}
        />
      </label>
      <span>/ {totalPages}</span>
    </form>
  )
}
