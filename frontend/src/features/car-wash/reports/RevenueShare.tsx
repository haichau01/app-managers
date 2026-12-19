import { revenueSharePercent } from '../../../calculations/revenueShare'
import { shareLabel } from './shareLabel'

interface RevenueShareProps {
  revenue: number
  total: number
}

/** Ô Tỷ trọng của bảng M15: thanh ngang và % doanh thu thuần so với tổng (1.40). */
export function ShareCell({ revenue, total }: RevenueShareProps) {
  return (
    <td className="report-share-column">
      <span className="report-share">
        <ShareBar revenue={revenue} total={total} />
        <span className="note">{shareLabel(revenue, total)}</span>
      </span>
    </td>
  )
}

/** Thanh chỉ để nhìn; số % đứng cạnh nên trình đọc màn hình không cần đọc thanh. */
export function ShareBar({ revenue, total }: RevenueShareProps) {
  const percent = revenueSharePercent(BigInt(revenue), BigInt(total))
  return (
    <span className="report-share-bar" aria-hidden="true">
      <span style={{ width: `${String(percent)}%` }} />
    </span>
  )
}
