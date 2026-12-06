/**
 * Kính lúp đặt trong ô tìm (bọc ô bằng `.search-field`), thay cho nhãn chữ.
 * SVG viết thẳng vì chính sách bảo mật chỉ cho ảnh từ máy chủ, chặn ảnh data:.
 */
export function SearchIcon() {
  return (
    <svg className="search-icon" viewBox="0 0 24 24" aria-hidden="true" focusable="false">
      <circle cx="11" cy="11" r="7" />
      <line x1="16.5" y1="16.5" x2="21" y2="21" />
    </svg>
  )
}
