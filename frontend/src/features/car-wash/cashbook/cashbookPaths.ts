/** Đường dẫn các màn sổ quỹ; app khai cùng giá trị ở pages.ts cho menu. */
export const cashbookPath = '/cashbook'
/** M13 */
export const fundBalancesPath = `${cashbookPath}/funds`
/** M14 */
export const newFundEntryPath = `${cashbookPath}/new`

export function fundEntryDetailPath(fundEntryId: number): string {
  return `${cashbookPath}/entries/${String(fundEntryId)}`
}

/** Thêm, sửa, ngừng dùng tài khoản ở M20 (phần form của M13). */
export const fundsSettingsPath = '/settings/funds'

/** Tham số trên địa chỉ trang M12; M13 dùng để mở giao dịch của một quỹ. */
export const cashbookParams = { scope: 'tab', fundId: 'fund', kind: 'kind' } as const
