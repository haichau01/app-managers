import { groupThousands, moneyInputDigits } from '../format/money'
import { selectAllOnFocus } from './selectAllOnFocus'

interface MoneyInputProps {
  id: string
  /** Chỉ chữ số, ví dụ "1500000"; ô hiện "1.500.000". */
  value: string
  inputRef?: (element: HTMLElement | null) => void
  describedBy?: string
  isRequired?: boolean
  isInvalid?: boolean
  onChange: (digits: string) => void
}

/** Ô tiền tự chèn dấu chấm ngăn nghìn (8.5), mở bàn phím số, chạm thì chọn hết số cũ (8.3); giữ trong form chỉ chữ số. */
export function MoneyInput({
  id,
  value,
  inputRef,
  describedBy,
  isRequired = false,
  isInvalid = false,
  onChange,
}: MoneyInputProps) {
  return (
    <input
      ref={inputRef}
      id={id}
      className="text-input number-input"
      type="text"
      inputMode="numeric"
      onFocus={selectAllOnFocus}
      value={groupThousands(value)}
      autoComplete="off"
      aria-describedby={describedBy}
      aria-required={isRequired}
      aria-invalid={isInvalid}
      onChange={(event) => {
        onChange(moneyInputDigits(event.target.value))
      }}
    />
  )
}
