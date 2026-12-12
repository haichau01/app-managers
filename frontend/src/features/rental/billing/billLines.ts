import { groupThousands, formatDecimal } from '../../../shared/format/money'
import type { BillDetail, BillLine } from '../rentalApi'
import { daysInPeriod } from './billingPeriod'
import { formatWaterReading } from './readingText'

/** Một dòng của hoá đơn trên màn (PM10). */
export interface BillRow {
  readonly label: string
  readonly note: string
  /** Âm với khoản trừ. */
  readonly amount: number
}

/** Các dòng để hiện: phí dịch vụ gộp làm một như bản thiết kế, còn lại mỗi khoản một dòng. */
export function billRowsOf(bill: Pick<BillDetail, 'lines' | 'period'>): readonly BillRow[] {
  const services = bill.lines.filter((line) => line.kind === 'SERVICE')
  const rowsOf = (...kinds: readonly BillLine['kind'][]) =>
    bill.lines
      .filter((line) => kinds.includes(line.kind))
      .map((line) => ({
        label: line.description,
        note: noteOf(line, bill.period),
        amount: line.kind === 'DEDUCTION' ? -line.lineAmount : line.lineAmount,
      }))

  return [
    ...rowsOf('RENT', 'ELECTRICITY', 'WATER'),
    ...(services.length === 0
      ? []
      : [
          {
            label: 'Dịch vụ',
            note: services.map(serviceNoteOf).join(' · '),
            amount: services.reduce((total, line) => total + line.lineAmount, 0),
          },
        ]),
    ...rowsOf('ADDITION', 'DEDUCTION'),
  ]
}

function noteOf(line: BillLine, period: string): string {
  const price = groupThousands(String(line.unitPrice ?? 0))
  const quantity = formatDecimal(line.quantity ?? '0')
  switch (line.unit) {
    case 'DAY': {
      const monthDays = String(daysInPeriod(period))
      return quantity === monthDays ? 'Cả tháng' : `${quantity}/${monthDays} ngày × ${price}`
    }
    case 'KILOWATT_HOUR':
      return `${readingsOf(line, formatDecimal)} = ${quantity} kWh × ${price}`
    case 'CUBIC_METER':
      return `${readingsOf(line, formatWaterReading)} = ${formatWaterReading(line.quantity ?? '0')} m³ × ${price}`
    case 'PERSON':
      return `${quantity} người × ${price}`
    case 'ROOM':
      return 'Khoán theo phòng'
    default:
      return line.kind === 'DEDUCTION' ? 'Khoản trừ' : 'Khoản cộng'
  }
}

function readingsOf(line: BillLine, format: (text: string) => string): string {
  const { previousReading, currentReading, oldMeterFinal, newMeterStart } = line
  const span = (from: string | null, to: string | null) =>
    `${format(from ?? '0')} → ${format(to ?? '0')}`
  if (oldMeterFinal !== null) {
    return `${span(previousReading, oldMeterFinal)}, đồng hồ mới ${span(newMeterStart, currentReading)}`
  }
  return span(previousReading ?? newMeterStart, currentReading)
}

function serviceNoteOf(line: BillLine): string {
  const price = `${line.description} ${groupThousands(String(line.unitPrice ?? 0))}`
  return line.unit === 'ROOM' ? price : `${price} × ${formatDecimal(line.quantity ?? '0')}`
}
