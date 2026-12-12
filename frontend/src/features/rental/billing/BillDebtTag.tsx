import { StatusTag } from '../StatusTag'

/** Nhãn của hoá đơn chưa huỷ (PF06). */
export function BillDebtTag({ debtAmount }: { debtAmount: number }) {
  return debtAmount > 0 ? (
    <StatusTag tone="bad">Còn nợ</StatusTag>
  ) : (
    <StatusTag tone="ok">Đã thu đủ</StatusTag>
  )
}
