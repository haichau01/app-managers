import { formatMoney } from '../../../shared/format/money'
import { ElectricityIcon, WaterIcon } from '../rentalIcons'
import { roomName, waterPriceUnits } from '../rentalLabels'
import { StatusTag, type TagTone } from '../StatusTag'
import {
  BillLink,
  MeterProblem,
  NewReading,
  PreviousReading,
  ReplacementFields,
  type MeterRowProps,
} from './MeterFields'
import { usageLabel, type RowStatus } from './meterSheet'

const statusTags: Readonly<Record<RowStatus, { readonly tone: TagTone; readonly label: string }>> =
  {
    BILLED: { tone: 'ok', label: 'Đã có hoá đơn' },
    CLOSED: { tone: 'idle', label: 'Đã có hoá đơn tháng sau' },
    EMPTY: { tone: 'idle', label: 'Chưa nhập' },
    WRONG: { tone: 'idle', label: 'Đang nhập' },
    READY: { tone: 'ok', label: 'Đã nhập' },
  }

function tagOf({ state, problems, isTyping }: MeterRowProps): { tone: TagTone; label: string } {
  if (problems.electricity !== null || problems.water !== null) {
    const isDecreased = [state.electricity, state.water].some(
      (meter) => meter?.kind === 'DECREASED',
    )
    return { tone: 'bad', label: isDecreased ? 'Số mới nhỏ hơn số cũ' : 'Cần sửa số' }
  }
  return isTyping && state.status === 'EMPTY' ? statusTags.WRONG : statusTags[state.status]
}

/** Một phòng ở điện thoại (P08). */
export function MeterCard(props: MeterRowProps) {
  const { sheet, row, state } = props
  const tag = tagOf(props)
  const electricity = usageLabel(state.electricity, 'electricity')
  const water = usageLabel(state.water, 'water')

  return (
    <li className="rental-panel meter-card">
      <div className="meter-card-header">
        <div>
          <h2>{roomName(row.roomCode)}</h2>
          <p className="note">{row.mainTenantName}</p>
        </div>
        <StatusTag tone={tag.tone}>{tag.label}</StatusTag>
      </div>
      {state.status !== 'CLOSED' && (
        <>
          <div className="meter-line">
            <div className="meter-before">
              <span className="note meter-name">
                <ElectricityIcon />
                Điện
              </span>
              <span className="note meter-previous">
                Cũ{' '}
                <b>
                  <PreviousReading {...props} meter="electricity" />
                </b>
              </span>
            </div>
            <NewReading {...props} meter="electricity" />
          </div>
          <ReplacementFields {...props} meter="electricity" />
          {state.water === null && (
            <div className="meter-line">
              <span className="note meter-name">
                <WaterIcon />
                Nước
              </span>
              <span className="meter-fixed-water">
                {formatMoney(sheet.waterPrice)}
                {waterPriceUnits[sheet.waterPricing].slice(1)}
              </span>
            </div>
          )}
          {state.water !== null && (
            <>
              <div className="meter-line">
                <div className="meter-before">
                  <span className="note meter-name">
                    <WaterIcon />
                    Nước
                  </span>
                  <span className="note meter-previous">
                    {row.previous.waterReading !== null && 'Cũ '}
                    <b>
                      <PreviousReading {...props} meter="water" />
                    </b>
                  </span>
                </div>
                <NewReading {...props} meter="water" />
              </div>
              <ReplacementFields {...props} meter="water" />
            </>
          )}
          <MeterProblem {...props} meter="electricity" />
          <MeterProblem {...props} meter="water" />
        </>
      )}
      {(state.status === 'READY' || state.status === 'BILLED') && (
        <div className="meter-card-footer">
          <p className="note">
            Dùng {electricity} kWh{water !== '' && ` · ${water} m³`}
          </p>
          <BillLink row={row} />
        </div>
      )}
    </li>
  )
}
