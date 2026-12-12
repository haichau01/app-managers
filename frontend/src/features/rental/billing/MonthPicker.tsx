import { currentPeriod, shiftPeriod, shortMonth } from './billingPeriod'

// Đủ để ghi bù; tháng cũ hơn mở bằng nút lùi tháng ở máy tính
const monthChoiceCount = 12

interface MonthPickerProps {
  /** Dạng 2026-12. */
  period: string
  onChange: (period: string) => void
}

/** Chọn tháng: điện thoại là ô chọn, máy tính là nút tháng trước, tháng sau (PM09). */
export function MonthPicker({ period, onChange }: MonthPickerProps) {
  const current = currentPeriod()
  const previous = shiftPeriod(period, -1)
  const next = shiftPeriod(period, 1)
  const recent = Array.from({ length: monthChoiceCount }, (_, index) =>
    shiftPeriod(current, -index),
  )
  const choices = recent.includes(period) ? recent : [...recent, period]

  return (
    <>
      <select
        className="text-input month-select narrow-only"
        aria-label="Tháng"
        value={period}
        onChange={(event) => {
          onChange(event.target.value)
        }}
      >
        {choices.map((choice) => (
          <option key={choice} value={choice}>
            {monthLabel(choice)}
          </option>
        ))}
      </select>
      <div className="rental-chips month-steps wide-only" role="group" aria-label="Tháng">
        <button
          type="button"
          className="filter-button"
          aria-label={`Tháng trước, ${monthLabel(previous)}`}
          onClick={() => {
            onChange(previous)
          }}
        >
          ‹ {shortMonth(previous)}
        </button>
        <span className="month-current">{monthLabel(period)}</span>
        <button
          type="button"
          className="filter-button"
          aria-label={`Tháng sau, ${monthLabel(next)}`}
          disabled={next > current}
          onClick={() => {
            onChange(next)
          }}
        >
          {shortMonth(next)} ›
        </button>
      </div>
    </>
  )
}

function monthLabel(period: string): string {
  return `${shortMonth(period)}/${period.slice(0, 4)}`
}
