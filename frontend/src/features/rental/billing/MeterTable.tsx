import { formatMoney } from '../../../shared/format/money'
import {
  BillLink,
  MeterProblem,
  NewReading,
  PreviousReading,
  ReplacementFields,
  type MeterRowProps,
} from './MeterFields'
import { usageLabel } from './meterSheet'

/** Bảng chốt chỉ số ở máy tính (D08). */
export function MeterTable({ rows }: { rows: readonly MeterRowProps[] }) {
  const isWaterMetered = rows.some((row) => row.state.water !== null)

  return (
    <div className="rental-table-frame">
      <table className="rental-table meter-table">
        <thead>
          <tr>
            <th scope="col">Phòng</th>
            <th scope="col" className="rental-number-cell">
              Điện cũ
            </th>
            <th scope="col" className="meter-input-column">
              Điện mới
            </th>
            <th scope="col" className="rental-number-cell">
              kWh
            </th>
            {isWaterMetered && (
              <>
                <th scope="col" className="rental-number-cell">
                  Nước cũ
                </th>
                <th scope="col" className="meter-input-column">
                  Nước mới
                </th>
                <th scope="col" className="rental-number-cell">
                  m³
                </th>
              </>
            )}
            <th scope="col" className="rental-number-cell">
              {isWaterMetered ? 'Tạm tính' : 'Tiền điện'}
            </th>
            <th scope="col">
              <span className="visually-hidden">Hoá đơn</span>
            </th>
          </tr>
        </thead>
        {rows.map((row) => (
          <MeterTableRow key={row.row.leaseId} {...row} />
        ))}
      </table>
    </div>
  )
}

function MeterTableRow(props: MeterRowProps) {
  const { row, state, values, problems } = props
  const hasProblem = problems.electricity !== null || problems.water !== null
  const hasDetails = hasProblem || values.electricity.isReplaced || values.water.isReplaced
  const columnCount = state.water === null ? 6 : 9

  return (
    <tbody className={hasProblem ? 'meter-row-wrong' : undefined}>
      <tr>
        <th scope="row">
          {row.roomCode}
          <span className="note meter-tenant">{row.mainTenantName}</span>
        </th>
        <td className="rental-number-cell rental-muted">
          <PreviousReading {...props} meter="electricity" />
        </td>
        <td>
          <NewReading {...props} meter="electricity" />
        </td>
        <td className="rental-number-cell">
          {problems.electricity === null ? usageLabel(state.electricity, 'electricity') : '?'}
        </td>
        {state.water !== null && (
          <>
            <td className="rental-number-cell rental-muted">
              <PreviousReading {...props} meter="water" />
            </td>
            <td>
              <NewReading {...props} meter="water" />
            </td>
            <td className="rental-number-cell">
              {problems.water === null ? usageLabel(state.water, 'water') : '?'}
            </td>
          </>
        )}
        <td className="rental-number-cell">
          {state.amount === null ? '—' : formatMoney(state.amount)}
        </td>
        <td>
          <BillLink row={row} />
          {state.status === 'CLOSED' && <span className="note">Đã có hoá đơn tháng sau</span>}
        </td>
      </tr>
      {hasDetails && (
        <tr className="meter-details">
          <td colSpan={columnCount}>
            <ReplacementFields {...props} meter="electricity" />
            <MeterProblem {...props} meter="electricity" />
            <ReplacementFields {...props} meter="water" />
            <MeterProblem {...props} meter="water" />
          </td>
        </tr>
      )}
    </tbody>
  )
}
