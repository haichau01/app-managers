import { formatMoney } from '../../../shared/format/money'
import type { BillDetail, Fund } from '../rentalApi'
import { roomName } from '../rentalLabels'
import { formatPeriod } from './billingPeriod'
import { billRowsOf } from './billLines'

/** Số khách cần trả lúc này, gồm cả nợ các tháng trước. */
export function amountToPayOf(bill: BillDetail): number {
  return bill.debtAmount + bill.previousDebt
}

/** Các tài khoản ngân hàng đang dùng để khách chuyển tiền. */
export function transferAccountsOf(funds: readonly Fund[]): readonly Fund[] {
  return funds.filter((fund) => fund.kind === 'BANK_ACCOUNT' && fund.isActive && fund.accountNumber)
}

/**
 * Nội dung hoá đơn gửi khách qua Zalo (PF16): các khoản, số cần trả và tài khoản của khu. Khách khác có thể đọc được tin
 * nhắn nên chỉ ghi phòng, không ghi tên.
 */
export function billMessageOf(
  bill: BillDetail,
  propertyName: string,
  funds: readonly Fund[],
): string {
  const amountToPay = amountToPayOf(bill)

  return [
    `${propertyName} - ${roomName(bill.roomCode)}`,
    `Hoá đơn tháng ${formatPeriod(bill.period)} (${bill.code})`,
    '',
    ...billRowsOf(bill).map((row) => `- ${row.label}: ${formatMoney(row.amount)} (${row.note})`),
    `Tổng: ${formatMoney(bill.totalAmount)}`,
    ...(bill.paidAmount > 0 ? [`Đã trả: ${formatMoney(bill.paidAmount)}`] : []),
    ...(bill.previousDebt > 0 ? [`Nợ các tháng trước: ${formatMoney(bill.previousDebt)}`] : []),
    '',
    amountToPay > 0 ? `CẦN TRẢ: ${formatMoney(amountToPay)}` : 'Đã trả đủ. Cảm ơn bạn!',
    ...(amountToPay > 0
      ? transferAccountsOf(funds).map((fund) =>
          ['Chuyển khoản:', fund.bankName ?? fund.name, fund.accountNumber].join(' '),
        )
      : []),
  ].join('\n')
}
