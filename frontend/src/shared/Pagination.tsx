interface PaginationProps {
  page: number
  totalPages: number
  onChange: (page: number) => void
}

/** Chuyển trang danh sách: đầu, trước, chọn số trang, sau, cuối. Một trang thì không hiện. Nút cao 48 px (8.3). */
export function Pagination({ page, totalPages, onChange }: PaginationProps) {
  if (totalPages <= 1) {
    return null
  }

  const isFirstPage = page <= 1
  const isLastPage = page >= totalPages
  const pageNumbers = Array.from({ length: totalPages }, (_, index) => index + 1)

  // Mũi tên chỉ để nhìn, trình đọc màn hình đọc chữ
  return (
    <nav className="pagination" aria-label="Chuyển trang">
      <button
        type="button"
        className="button"
        disabled={isFirstPage}
        onClick={() => {
          onChange(1)
        }}
      >
        <span aria-hidden="true">«</span> Đầu
      </button>
      <button
        type="button"
        className="button"
        disabled={isFirstPage}
        onClick={() => {
          onChange(page - 1)
        }}
      >
        <span aria-hidden="true">‹</span> Trước
      </button>
      {/* Chọn số để nhảy thẳng tới trang cần xem */}
      <label className="pagination-status">
        Trang
        <select
          className="text-input pagination-select"
          value={page}
          onChange={(event) => {
            onChange(Number(event.target.value))
          }}
        >
          {pageNumbers.map((pageNumber) => (
            <option key={pageNumber} value={pageNumber}>
              {pageNumber}
            </option>
          ))}
        </select>
        / {totalPages}
      </label>
      <button
        type="button"
        className="button"
        disabled={isLastPage}
        onClick={() => {
          onChange(page + 1)
        }}
      >
        Sau <span aria-hidden="true">›</span>
      </button>
      <button
        type="button"
        className="button"
        disabled={isLastPage}
        onClick={() => {
          onChange(totalPages)
        }}
      >
        Cuối <span aria-hidden="true">»</span>
      </button>
    </nav>
  )
}
