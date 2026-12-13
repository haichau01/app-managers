import {
  formatDate,
  instantOfVietnamDateTimeInput,
  vietnamDateOf,
  vietnamDateTimeInputOf,
} from '../../shared/format/dateTime'
import type { Fund } from './rentalApi'

/** Câu báo khi giờ của phiếu ở tương lai hoặc trước ngày bắt đầu của quỹ; máy chủ kiểm tra lại. */
export function occurredAtErrorOf(
  occurredAt: string,
  funds: readonly (Fund | undefined)[],
  now: Date,
): string | undefined {
  if (occurredAt > vietnamDateTimeInputOf(now)) {
    return 'Thời gian không được ở tương lai'
  }
  const date = occurredAt === '' ? vietnamDateOf(now) : occurredAt.slice(0, 10)
  const startedLater = funds.find((fund) => fund !== undefined && date < fund.startDate)
  return (
    startedLater &&
    `Không ghi trước ngày bắt đầu của ${startedLater.name} (${formatDate(startedLater.startDate)})`
  )
}

/** null khi để trống: máy chủ lấy giờ lúc ghi. */
export function occurredAtToApi(occurredAt: string): string | null {
  return occurredAt === '' ? null : instantOfVietnamDateTimeInput(occurredAt)
}
