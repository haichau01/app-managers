interface PaginationProps {
  page: number
  totalPages: number
  onChange: (page: number) => void
}

/** Chuyển trang danh sách; một trang thì không hiện. Nút cao 48 px (8.3). */
export function Pagination({ page, totalPages, onChange }: PaginationProps) {
  if (totalPages <= 1) {
    return null
  }

  return (
    <nav className="pagination" aria-label="Chuyển trang">
      <button
        type="button"
        className="button"
        disabled={page <= 1}
        onClick={() => {
          onChange(page - 1)
        }}
      >
        ‹ Trang trước
      </button>
      <span className="pagination-status" aria-live="polite">
        Trang {page}/{totalPages}
      </span>
      <button
        type="button"
        className="button"
        disabled={page >= totalPages}
        onClick={() => {
          onChange(page + 1)
        }}
      >
        Trang sau ›
      </button>
    </nav>
  )
}
