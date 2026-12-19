import { SearchIcon } from '../../shared/SearchIcon'

interface RentalSearchProps {
  /** Tìm được theo gì, ví dụ "Tìm phòng, tên khách". */
  label: string
  value: string
  onChange: (search: string) => void
  className?: string
}

/** Ô tìm có kính lúp của phòng trọ; so khớp bằng `matchesSearch`. */
export function RentalSearch({ label, value, onChange, className = '' }: RentalSearchProps) {
  return (
    <div className={`search-field ${className}`}>
      <SearchIcon />
      <input
        className="text-input"
        type="search"
        placeholder={label}
        aria-label={label}
        autoComplete="off"
        value={value}
        onChange={(event) => {
          onChange(event.target.value)
        }}
      />
    </div>
  )
}
