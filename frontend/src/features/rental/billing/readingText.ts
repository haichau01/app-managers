import { formatDecimal } from '../../../shared/format/money'

/** Số nước luôn có một số lẻ như trên đồng hồ: "85" thành "85,0". */
export function formatWaterReading(text: string): string {
  return formatDecimal(text.includes('.') ? text : `${text}.0`)
}
