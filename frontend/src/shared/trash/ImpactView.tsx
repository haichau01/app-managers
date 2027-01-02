import { formatDecimal, formatMoney } from '../format/money'
import type { DeletionImpact } from './trashApi'
import './trash.css'

// Theo thứ tự người dùng quan tâm; bảng không có ở đây thì không hiện
const rowLabels: readonly (readonly [type: string, label: string])[] = [
  ['rooms', 'phòng'],
  ['leases', 'hợp đồng'],
  ['orders', 'hoá đơn, đơn hàng'],
  ['bills', 'hoá đơn phòng'],
  ['fund_entries', 'phiếu trong sổ quỹ'],
  ['debt_receipts', 'phiếu thu nợ'],
  ['stock_documents', 'phiếu kho'],
  ['tenants', 'khách thuê, gồm ảnh CCCD'],
  ['customers', 'khách hàng'],
]

interface ImpactViewProps {
  impact: DeletionImpact
  /** Khôi phục thì số liệu trở lại, không cần cảnh báo mất dữ liệu. */
  isRestoring?: boolean
}

/** Bảng ảnh hưởng (mục 4.12): mất gì, quỹ, doanh thu, nợ, kho đổi thế nào. */
export function ImpactView({ impact, isRestoring = false }: ImpactViewProps) {
  const rows = rowLabels.flatMap(([type, label]) => {
    const count = impact.rows.find((row) => row.type === type)?.count ?? 0
    return count > 0 ? [`${String(count)} ${label}`] : []
  })
  const { revenue, debt } = impact

  return (
    <ul className="impact-list">
      {impact.isOccupied && !isRestoring && (
        <li className="impact-danger">Đang có người thuê. Hợp đồng đang ở sẽ mất theo.</li>
      )}
      {impact.keptDocumentCount > 0 && (
        <li>
          Đang có trong {impact.keptDocumentCount} hoá đơn, phiếu. Các hoá đơn, phiếu này giữ
          nguyên, chỉ còn ghi tên.
        </li>
      )}
      {(impact.isUsed || rows.length > 1) && rows.length > 0 && impact.keptDocumentCount === 0 && (
        <li>
          {isRestoring ? 'Trở lại' : 'Mất theo'}: {rows.join(', ')}.
        </li>
      )}
      {impact.funds.map((fund) => (
        <AmountChangeRow key={fund.name} label={fund.name} {...fund} />
      ))}
      {revenue !== null && (
        <li>
          Doanh thu {revenue.change < 0 ? 'giảm' : 'tăng'}{' '}
          <strong>{formatMoney(Math.abs(revenue.change))}</strong>, {monthsOf(revenue)}
        </li>
      )}
      {debt !== null && <AmountChangeRow label="Khách còn nợ" {...debt} />}
      {impact.stock.map((product) => (
        <li key={product.name} className={isNegative(product.after) ? 'impact-danger' : undefined}>
          Tồn {product.name}: {formatDecimal(product.before)} →{' '}
          <strong>{formatDecimal(product.after)}</strong>
        </li>
      ))}
    </ul>
  )
}

function AmountChangeRow({
  label,
  before,
  after,
}: {
  label: string
  before: number
  after: number
}) {
  return (
    <li className={after < 0 ? 'impact-danger' : undefined}>
      {label}: {formatMoney(before)} → <strong>{formatMoney(after)}</strong>
      {after < 0 && ' (âm)'}
    </li>
  )
}

function monthsOf({
  fromMonth,
  toMonth,
}: {
  readonly fromMonth: string
  readonly toMonth: string
}) {
  return fromMonth === toMonth
    ? `tháng ${formatMonth(fromMonth)}`
    : `từ tháng ${formatMonth(fromMonth)} đến ${formatMonth(toMonth)}`
}

// 2026-12 thành 12/2026
function formatMonth(month: string): string {
  return month.split('-').reverse().join('/')
}

function isNegative(quantity: string): boolean {
  return quantity.startsWith('-')
}
