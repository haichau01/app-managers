import { formatMoney } from '../../shared/format/money'
import type {
  FundDirection,
  FundEntryKind,
  RoomStatus,
  ServiceFeeBasis,
  WaterPricing,
} from './rentalApi'

export const waterPricingLabels: Readonly<Record<WaterPricing, string>> = {
  PER_CUBIC_METER: 'Theo khối',
  PER_PERSON: 'Theo người',
  PER_ROOM: 'Khoán theo phòng',
}

export const waterPriceUnits: Readonly<Record<WaterPricing, string>> = {
  PER_CUBIC_METER: 'đ/m³',
  PER_PERSON: 'đ/người',
  PER_ROOM: 'đ/phòng',
}

export const roomStatusLabels: Readonly<Record<RoomStatus, string>> = {
  VACANT: 'Trống',
  OCCUPIED: 'Đang thuê',
  UNDER_REPAIR: 'Đang sửa',
}

export const serviceFeeBasisLabels: Readonly<Record<ServiceFeeBasis, string>> = {
  PER_ROOM: 'Phòng',
  PER_PERSON: 'Người',
  PER_VEHICLE: 'Xe',
}

export const fundEntryKindLabels: Readonly<Record<FundEntryKind, string>> = {
  OTHER_IN: 'Thu khác',
  EXPENSE: 'Chi phí',
  FUND_TRANSFER: 'Chuyển quỹ',
  DEPOSIT_IN: 'Nhận cọc',
  DEPOSIT_OUT: 'Trả cọc',
  RENT_IN: 'Thu tiền phòng',
  RENT_OUT: 'Trả lại tiền phòng',
}

// Nhiều người đặt mã phòng là "Phòng 4": không ghi thành "Phòng Phòng 4"
const roomWordPattern = /^phòng\s+/i

/** "Phòng 101", kể cả khi mã đã có sẵn chữ Phòng. */
export function roomName(code: string): string {
  return `Phòng ${bareRoomCode(code)}`
}

/** Mã bỏ chữ Phòng ở đầu, để ghép vào câu như "Thu tiền phòng 4". */
export function bareRoomCode(code: string): string {
  return code.normalize('NFC').replace(roomWordPattern, '')
}

/** Số tiền có dấu: + thu, − chi (PM12). */
export function signedAmount(direction: FundDirection, amount: number): string {
  return `${direction === 'IN' ? '+' : '−'}${formatMoney(amount)}`
}

/** Tên ngân hàng và 4 số cuối: "Vietcombank · •••• 6688"; trống với quỹ tiền mặt. */
export function bankAccountNote(fund: {
  readonly bankName: string | null
  readonly accountNumber: string | null
}): string {
  const lastDigits = fund.accountNumber === null ? null : `•••• ${fund.accountNumber.slice(-4)}`
  return [fund.bankName, lastDigits].filter((part) => part !== null).join(' · ')
}

/** Các giá trị theo đúng thứ tự khai ở bảng chữ, để vẽ các lựa chọn. */
export function choicesOf<TValue extends string>(
  labels: Readonly<Record<TValue, string>>,
): readonly { readonly value: TValue; readonly label: string }[] {
  return (Object.entries(labels) as [TValue, string][]).map(([value, label]) => ({ value, label }))
}
