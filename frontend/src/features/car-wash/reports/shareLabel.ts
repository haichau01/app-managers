import { revenueSharePercent } from '../../../calculations/revenueShare'

/** "94%"; có bán mà làm tròn ra 0 thì ghi "<1%" để không tưởng là không bán. */
export function shareLabel(revenue: number, total: number): string {
  const percent = revenueSharePercent(BigInt(revenue), BigInt(total))
  return percent === 0 && revenue > 0 ? '<1%' : `${String(percent)}%`
}
