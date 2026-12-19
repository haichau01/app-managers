import { useState } from 'react'
import { Sheet } from '../sheet/Sheet'
import {
  customPeriod,
  periodDates,
  periodLabel,
  periodPresets,
  presetName,
  presetPeriod,
  type Period,
} from './period'
import './PeriodPicker.css'

interface PeriodPickerProps {
  period: Period
  /** Ngày hôm nay theo giờ Việt Nam; không chọn ngày sau ngày này. */
  today: string
  onChange: (period: Period) => void
}

/** M18 rút gọn: nút hiện kỳ đang xem; bấm mở bảng mục nhanh và Tuỳ chỉnh. Không cần mạng để chọn. */
export function PeriodPicker({ period, today, onChange }: PeriodPickerProps) {
  const [isOpen, setIsOpen] = useState(false)

  function apply(next: Period) {
    onChange(next)
    setIsOpen(false)
  }

  return (
    <>
      <button
        type="button"
        className="button period-button"
        aria-haspopup="dialog"
        onClick={() => {
          setIsOpen(true)
        }}
      >
        <svg
          className="period-button-icon"
          viewBox="0 0 24 24"
          width="20"
          height="20"
          aria-hidden="true"
        >
          <rect x="3" y="5" width="18" height="16" rx="3" />
          <path d="M3 10h18M8 3v4M16 3v4" />
        </svg>
        {periodLabel(period)} <span className="period-button-chevron">▾</span>
      </button>
      {isOpen && (
        <Sheet
          title="Chọn thời gian"
          onClose={() => {
            setIsOpen(false)
          }}
        >
          <ul className="period-presets">
            {periodPresets
              .filter((preset) => preset !== 'CUSTOM')
              .map((preset) => (
                <li key={preset}>
                  <button
                    type="button"
                    className="period-preset"
                    aria-pressed={period.preset === preset}
                    onClick={() => {
                      apply(presetPeriod(preset, today))
                    }}
                  >
                    <span>{presetName(preset)}</span>
                    <PresetDates period={presetPeriod(preset, today)} />
                  </button>
                </li>
              ))}
          </ul>
          {/* Hai ô ngày chỉ hiện khi Tuỳ chỉnh (M18, sửa ở 1.40) */}
          <details className="period-custom" open={period.preset === 'CUSTOM'}>
            <summary>{presetName('CUSTOM')}</summary>
            <CustomPeriodForm period={period} today={today} onApply={apply} />
          </details>
        </Sheet>
      )}
    </>
  )
}

interface CustomPeriodFormProps {
  period: Period
  today: string
  onApply: (period: Period) => void
}

function CustomPeriodForm({ period, today, onApply }: CustomPeriodFormProps) {
  const [from, setFrom] = useState(period.from)
  const [to, setTo] = useState(period.to)
  const [error, setError] = useState('')

  return (
    <form
      className="form"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        const result = customPeriod(from, to, today)
        if (!result.ok) {
          setError(result.reason)
          return
        }
        onApply(result.period)
      }}
    >
      <div className="period-custom-fields">
        <div className="field">
          <label className="field-label" htmlFor="period-from">
            Từ ngày
          </label>
          <input
            id="period-from"
            className="text-input"
            type="date"
            max={today}
            value={from}
            onChange={(event) => {
              setFrom(event.target.value)
            }}
          />
        </div>
        <div className="field">
          <label className="field-label" htmlFor="period-to">
            Đến ngày
          </label>
          <input
            id="period-to"
            className="text-input"
            type="date"
            max={today}
            value={to}
            onChange={(event) => {
              setTo(event.target.value)
            }}
          />
        </div>
      </div>
      <p className="form-error" role="alert">
        {error}
      </p>
      <button type="submit" className="button-primary">
        Áp dụng
      </button>
    </form>
  )
}

function PresetDates({ period }: { period: Period }) {
  const dates = periodDates(period)
  return dates === '' ? null : <span className="note">{dates}</span>
}
