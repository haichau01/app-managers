import {
  isValidMeterReading,
  meteredAmount,
  meterUsage,
  usageText,
} from '../../../calculations/meterUsage'
import {
  decimalInputToApi,
  formatDecimal,
  isWellFormedNumberInput,
} from '../../../shared/format/money'
import type { LeaseReadingInput, MeterNumbers, MeterSheet, MeterSheetRow } from '../rentalApi'
import { formatWaterReading } from './readingText'

export type MeterName = 'electricity' | 'water'

/** Chữ đang gõ của một đồng hồ. */
export interface MeterValues {
  readonly reading: string
  /** Người dùng đã bấm Thay đồng hồ. */
  readonly isReplaced: boolean
  readonly oldMeterFinal: string
  readonly newMeterStart: string
}

export type RowValues = Readonly<Record<MeterName, MeterValues>>

export type MeterState =
  | { readonly kind: 'EMPTY' | 'INCOMPLETE' | 'INVALID' }
  /** `canReplace`: có thể là do thay đồng hồ, và chưa ghi. */
  | { readonly kind: 'DECREASED'; readonly canReplace: boolean }
  | { readonly kind: 'READY'; readonly usage: bigint }

/**
 * BILLED: đã có hoá đơn, chỉ xem. CLOSED: đã có hoá đơn tháng sau nên không chốt tháng này được nữa. EMPTY: chưa gõ gì, khi lưu
 * thì bỏ qua. WRONG: gõ dở hoặc sai, phải sửa mới lưu được. READY: đủ số.
 */
export type RowStatus = 'BILLED' | 'CLOSED' | 'EMPTY' | 'WRONG' | 'READY'

export interface RowState {
  readonly status: RowStatus
  readonly electricity: MeterState
  /** null khi khu không tính nước theo khối. */
  readonly water: MeterState | null
  /** Tiền điện, nước tính theo số đã gõ; null khi chưa đủ số. */
  readonly amount: bigint | null
}

const emptyMeter: MeterValues = {
  reading: '',
  isReplaced: false,
  oldMeterFinal: '',
  newMeterStart: '',
}

export function initialValuesOf(row: MeterSheetRow): RowValues {
  return {
    electricity: meterValuesOf(row.current?.electricity, formatDecimal),
    water: meterValuesOf(row.current?.water, formatWaterReading),
  }
}

function meterValuesOf(
  numbers: MeterNumbers | null | undefined,
  format: (text: string) => string,
): MeterValues {
  // Trống thì để trống: định dạng số nước thêm ",0" vào cả ô chưa gõ
  const formatTyped = (text: string | null) => (text === null || text === '' ? '' : format(text))
  return numbers
    ? {
        reading: formatTyped(numbers.reading),
        isReplaced: numbers.oldMeterFinal !== null,
        oldMeterFinal: formatTyped(numbers.oldMeterFinal),
        newMeterStart: formatTyped(numbers.newMeterStart),
      }
    : emptyMeter
}

export function previousReadingOf(row: MeterSheetRow, meter: MeterName): string | null {
  return meter === 'electricity' ? row.previous.electricityReading : row.previous.waterReading
}

export function rowStateOf(sheet: MeterSheet, row: MeterSheetRow, values: RowValues): RowState {
  const isWaterMetered = sheet.waterPricing === 'PER_CUBIC_METER'
  const electricity = meterStateOf(row.previous.electricityReading, values.electricity)
  const water = isWaterMetered ? meterStateOf(row.previous.waterReading, values.water) : null
  return {
    status: rowStatusOf(row, electricity, water),
    electricity,
    water,
    amount: amountOf(sheet, electricity, water),
  }
}

function rowStatusOf(
  row: MeterSheetRow,
  electricity: MeterState,
  water: MeterState | null,
): RowStatus {
  if (row.billId !== null) {
    return 'BILLED'
  }
  if (row.isLocked && row.current === null) {
    return 'CLOSED'
  }
  const kinds = [electricity.kind, water?.kind ?? electricity.kind]
  if (kinds.every((kind) => kind === 'EMPTY')) {
    return 'EMPTY'
  }
  return kinds.every((kind) => kind === 'READY') ? 'READY' : 'WRONG'
}

function amountOf(
  sheet: MeterSheet,
  electricity: MeterState,
  water: MeterState | null,
): bigint | null {
  if (electricity.kind !== 'READY' || (water !== null && water.kind !== 'READY')) {
    return null
  }
  const electricityAmount = meteredAmount(electricity.usage, sheet.electricityPrice)
  return water === null
    ? electricityAmount
    : electricityAmount + meteredAmount(water.usage, sheet.waterPrice)
}

function meterStateOf(previous: string | null, values: MeterValues): MeterState {
  const { reading, isReplaced, oldMeterFinal, newMeterStart } = values
  // Lần trước không chốt thì cần số đầu, không cần số cuối đồng hồ cũ
  const needsStart = isReplaced || previous === null
  if (reading === '' && !isReplaced && newMeterStart === '') {
    return { kind: 'EMPTY' }
  }

  const needed = [
    reading,
    ...(isReplaced ? [oldMeterFinal] : []),
    ...(needsStart ? [newMeterStart] : []),
  ]
  if (needed.some((text) => text === '')) {
    return { kind: 'INCOMPLETE' }
  }
  if (!needed.every(isReadingInput)) {
    return { kind: 'INVALID' }
  }
  const usage = meterUsage({
    ...toNumbers(values, previous),
    previous,
    current: decimalInputToApi(reading),
  })
  return usage === null ? { kind: 'DECREASED', canReplace: !needsStart } : { kind: 'READY', usage }
}

/** Chữ người dùng gõ có phải chỉ số hợp lệ không; dùng chung với form hợp đồng. */
export function isReadingInput(typed: string): boolean {
  return isWellFormedNumberInput(typed) && isValidMeterReading(decimalInputToApi(typed))
}

function toNumbers(values: MeterValues, previous: string | null): MeterNumbers {
  return {
    reading: decimalInputToApi(values.reading),
    oldMeterFinal: values.isReplaced ? decimalInputToApi(values.oldMeterFinal) : null,
    newMeterStart:
      values.isReplaced || previous === null ? decimalInputToApi(values.newMeterStart) : null,
  }
}

export function toReadingInput(
  sheet: MeterSheet,
  row: MeterSheetRow,
  values: RowValues,
): LeaseReadingInput {
  return {
    leaseId: row.leaseId,
    electricity: toNumbers(values.electricity, row.previous.electricityReading),
    water:
      sheet.waterPricing === 'PER_CUBIC_METER'
        ? toNumbers(values.water, row.previous.waterReading)
        : null,
  }
}

/** Tiêu thụ để hiện; trống khi chưa đủ số. */
export function usageLabel(state: MeterState | null, meter: MeterName): string {
  if (state?.kind !== 'READY') {
    return ''
  }
  const text = usageText(state.usage)
  return meter === 'electricity' ? formatDecimal(text) : formatWaterReading(text)
}

const problemMessages = {
  INCOMPLETE: 'Nhập nốt số, hoặc xoá hết để bỏ qua phòng này',
  INVALID: 'Tối đa 1 số lẻ sau dấu phẩy, ví dụ 50,5',
  DECREASED: 'Gõ nhầm số? Hay đã thay đồng hồ?',
  DECREASED_AFTER_REPLACING: 'Số sau nhỏ hơn số trước. Kiểm tra lại các số của hai đồng hồ',
} as const

/**
 * Câu nhắc của một đồng hồ; null khi không có gì sai hoặc chưa đến lúc nhắc. Đang gõ dở "13" của "1.370" thì chưa báo nhỏ hơn
 * số cũ; phòng thiếu số chỉ báo sau khi bấm lưu.
 */
export function problemOf(
  state: RowState,
  meter: MeterName,
  { isTyping, isSubmitted }: { isTyping: boolean; isSubmitted: boolean },
): string | null {
  const meterState = state[meter]
  if (state.status !== 'WRONG' || meterState === null || meterState.kind === 'READY') {
    return null
  }
  if (meterState.kind === 'EMPTY' || meterState.kind === 'INCOMPLETE') {
    return isSubmitted ? problemMessages.INCOMPLETE : null
  }
  if (isTyping && !isSubmitted) {
    return null
  }
  if (meterState.kind !== 'DECREASED') {
    return problemMessages.INVALID
  }
  return meterState.canReplace
    ? problemMessages.DECREASED
    : problemMessages.DECREASED_AFTER_REPLACING
}
