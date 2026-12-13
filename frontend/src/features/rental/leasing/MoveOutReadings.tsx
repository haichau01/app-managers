import { useState } from 'react'
import { Link } from 'react-router'
import { formatPeriod } from '../billing/billingPeriod'
import {
  MeterProblem,
  NewReading,
  PreviousReading,
  ReplacementFields,
  type MeterRowProps,
} from '../billing/MeterFields'
import {
  previousReadingOf,
  problemOf,
  type MeterName,
  type RowState,
  type RowValues,
} from '../billing/meterSheet'
import { usePropertyScope } from '../properties/usePropertyScope'
import type { MeterSheet, MeterSheetRow } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'

interface MoveOutReadingsProps {
  sheet: MeterSheet
  row: MeterSheetRow
  values: RowValues
  state: RowState
  hasLaterBill: boolean
  /** Đã bấm Trả phòng: nhắc cả đồng hồ còn trống. */
  isSubmitted: boolean
  onChange: (values: RowValues) => void
}

/** Số cuối của điện, nước lúc trả phòng; cùng ô nhập, cách nhắc và ghi thay đồng hồ với Chốt chỉ số (PM08). */
export function MoveOutReadings({
  sheet,
  row,
  values,
  state,
  hasLaterBill,
  isSubmitted,
  onChange,
}: MoveOutReadingsProps) {
  const { property, canWrite } = usePropertyScope()
  const [typingMeter, setTypingMeter] = useState<MeterName | null>(null)

  if (hasLaterBill) {
    return (
      <p className="rental-warning" role="status">
        Phòng đã có hoá đơn của tháng sau tháng {formatPeriod(sheet.period)} nên chưa trả phòng vào
        ngày này được. Huỷ hoá đơn đó trước, hoặc chọn ngày trả khác.
      </p>
    )
  }

  const problem = (meter: MeterName) => {
    const kind = state[meter]?.kind
    return isSubmitted && (kind === 'EMPTY' || kind === 'INCOMPLETE')
      ? 'Nhập đủ số của đồng hồ'
      : problemOf(state, meter, { isTyping: typingMeter === meter, isSubmitted: false })
  }
  const props: MeterRowProps = {
    sheet,
    row,
    values,
    state,
    isReadOnly: !canWrite,
    isTyping: typingMeter !== null,
    problems: { electricity: problem('electricity'), water: problem('water') },
    onChange: (meter, meterValues) => {
      onChange({ ...values, [meter]: meterValues })
    },
    onTyping: setTypingMeter,
  }

  return (
    <>
      {row.billId !== null && (
        <p className="rental-warning" role="status">
          Tháng {formatPeriod(sheet.period)} đã có hoá đơn. App tính lại hoá đơn đó đến ngày trả
          phòng, số tiền đã thu vẫn giữ.{' '}
          <Link className="room-link" to={rentalPaths.bill(property.id, row.billId)}>
            Mở hoá đơn
          </Link>
        </p>
      )}
      <div className="rental-pair move-out-readings">
        <FinalReading {...props} meter="electricity" label="Điện cuối" />
        {state.water !== null && <FinalReading {...props} meter="water" label="Nước cuối" />}
      </div>
    </>
  )
}

function FinalReading({
  meter,
  label,
  ...props
}: MeterRowProps & { meter: MeterName; label: string }) {
  const hasPrevious = previousReadingOf(props.row, meter) !== null
  return (
    <div className="move-out-reading">
      {/* Ô nhập có tên đầy đủ cho trình đọc màn hình */}
      <span className="field-label">
        {label}{' '}
        {hasPrevious && (
          <span className="note">
            (cũ <PreviousReading {...props} meter={meter} />)
          </span>
        )}
      </span>
      {!hasPrevious && <PreviousReading {...props} meter={meter} />}
      <NewReading {...props} meter={meter} />
      <ReplacementFields {...props} meter={meter} />
      <MeterProblem {...props} meter={meter} />
    </div>
  )
}
