interface PaginationProps {
  page: number
  pageSize: number
  totalItems: number
  /** Tên thứ đang đếm, như "sản phẩm", cho câu "Đang xem 1–50 trong 120 sản phẩm". */
  itemName: string
  onChange: (page: number) => void
}

/**
 * Chuyển trang danh sách: câu cho biết đang xem dòng nào, rồi các nút đầu, trước, chọn số trang, sau, cuối.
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
  const pageNumbers = Array.from({ length: totalPages }, (_, index) => index + 1)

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
        {/* Chọn số để nhảy thẳng tới trang cần xem */}
        <label className="pagination-page">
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
