import { Link } from 'react-router'
import { selectAllOnFocus } from '../../../shared/form/selectAllOnFocus'
import { formatDecimal } from '../../../shared/format/money'
import { usePropertyScope } from '../properties/usePropertyScope'
import type { MeterSheet, MeterSheetRow } from '../rentalApi'
import { bareRoomCode } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import {
  previousReadingOf,
  type MeterName,
  type MeterValues,
  type RowState,
  type RowValues,
} from './meterSheet'
import { formatWaterReading } from './readingText'

/** Một phòng đang nhập, dùng cho thẻ ở điện thoại và hàng của bảng ở máy tính. */
export interface MeterRowProps {
  sheet: MeterSheet
  row: MeterSheetRow
  values: RowValues
  state: RowState
  isReadOnly: boolean
  isTyping: boolean
  problems: Readonly<Record<MeterName, string | null>>
  onChange: (meter: MeterName, values: MeterValues) => void
  /** Đang gõ ở đồng hồ nào; null khi rời ô. */
  onTyping: (meter: MeterName | null) => void
}

const meterNames: Readonly<Record<MeterName, string>> = { electricity: 'điện', water: 'nước' }

/** Số cũ; lần trước không chốt nước thì là ô nhập số đầu. */
export function PreviousReading({ meter, ...props }: MeterRowProps & { meter: MeterName }) {
  const previous = previousReadingOf(props.row, meter)
  if (previous === null) {
    return <MeterInput {...props} meter={meter} field="newMeterStart" label="Số đầu" />
  }
  return <>{meter === 'electricity' ? formatDecimal(previous) : formatWaterReading(previous)}</>
}

export function NewReading({ meter, ...props }: MeterRowProps & { meter: MeterName }) {
  return <MeterInput {...props} meter={meter} field="reading" label="Số mới" />
}

interface MeterInputProps extends MeterRowProps {
  meter: MeterName
  field: 'reading' | 'oldMeterFinal' | 'newMeterStart'
  label: string
  placeholder?: string
}

function MeterInput({
  row,
  values,
  isReadOnly,
  problems,
  onChange,
  onTyping,
  meter,
  field,
  label,
  placeholder = label,
}: MeterInputProps) {
  return (
    <input
      className="text-input number-input meter-input"
      type="text"
      inputMode="decimal"
      // Bàn phím điện thoại hiện phím Tiếp; phím này gửi Enter, form chuyển sang ô kế
      enterKeyHint="next"
      autoComplete="off"
      maxLength={12}
      placeholder={isReadOnly ? undefined : placeholder}
      aria-label={`${label} ${meterNames[meter]} phòng ${bareRoomCode(row.roomCode)}`}
      aria-invalid={problems[meter] !== null}
      aria-describedby={problems[meter] === null ? undefined : problemIdOf(row, meter)}
      readOnly={isReadOnly}
      value={values[meter][field]}
      onFocus={(event) => {
        selectAllOnFocus(event)
        onTyping(meter)
      }}
      onBlur={() => {
        onTyping(null)
      }}
      onChange={(event) => {
        onChange(meter, { ...values[meter], [field]: event.target.value.trim() })
      }}
    />
  )
}

function problemIdOf(row: MeterSheetRow, meter: MeterName): string {
  return `meter-problem-${String(row.leaseId)}-${meter}`
}

/** Câu nhắc của một đồng hồ và nút ghi thay đồng hồ (PF20). */
export function MeterProblem({ meter, ...props }: MeterRowProps & { meter: MeterName }) {
  const { row, state, values, problems, onChange } = props
  const problem = problems[meter]
  const meterState = state[meter]
  if (problem === null) {
    return null
  }
  const canReplace = meterState?.kind === 'DECREASED' && meterState.canReplace
  return (
    <div className="meter-problem">
      <p id={problemIdOf(row, meter)} className="field-error">
        {/* Điện thoại đã có nhãn này ở đầu thẻ */}
        {canReplace && (
          <span className="wide-only">Số {meterNames[meter]} mới nhỏ hơn số cũ. </span>
        )}
        {problem}
      </p>
      {/* shortcut: đồng hồ mới đã chạy quá số cũ thì không có nút này; gõ tạm số nhỏ để hiện nút. Đổi khi có người gặp */}
      {canReplace && (
        <button
          type="button"
          className="button button-plain"
          aria-label={`Thay đồng hồ ${meterNames[meter]} phòng ${bareRoomCode(row.roomCode)}`}
          onClick={() => {
            onChange(meter, { ...values[meter], isReplaced: true, newMeterStart: '0' })
          }}
        >
          Thay đồng hồ
        </button>
      )}
    </div>
  )
}

/** Hai số thêm khi thay đồng hồ giữa kỳ (PF20). */
export function ReplacementFields({ meter, ...props }: MeterRowProps & { meter: MeterName }) {
  const { values, isReadOnly, onChange } = props
  if (!values[meter].isReplaced) {
    return null
  }
  return (
    <div className="meter-replacement">
      <p className="note">Thay đồng hồ {meterNames[meter]}</p>
      <div className="meter-replacement-inputs">
        <label>
          <span className="note" aria-hidden="true">
            Số cuối đồng hồ cũ
          </span>
          <MeterInput
            {...props}
            meter={meter}
            field="oldMeterFinal"
            label="Số cuối đồng hồ cũ,"
            placeholder=""
          />
        </label>
        <label>
          <span className="note" aria-hidden="true">
            Số đầu đồng hồ mới
          </span>
          <MeterInput
            {...props}
            meter={meter}
            field="newMeterStart"
            label="Số đầu đồng hồ mới,"
            placeholder=""
          />
        </label>
        {!isReadOnly && (
          <button
            type="button"
            className="button button-plain"
            onClick={() => {
              onChange(meter, {
                ...values[meter],
                isReplaced: false,
                oldMeterFinal: '',
                newMeterStart: '',
              })
            }}
          >
            Không thay
          </button>
        )}
      </div>
    </div>
  )
}

export function BillLink({ row }: { row: MeterSheetRow }) {
  const { property } = usePropertyScope()
  return (
    row.billId !== null && (
      <Link className="rental-table-link" to={rentalPaths.bill(property.id, row.billId)}>
        Xem hoá đơn
      </Link>
    )
  )
}
