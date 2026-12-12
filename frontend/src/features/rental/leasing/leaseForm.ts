import type { FieldErrors } from '../../../shared/form/useFieldErrors'
import {
  decimalInputToApi,
  formatDecimal,
  isWellFormedNumberInput,
} from '../../../shared/format/money'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { parseScaledDecimal } from '../../../calculations/money'
import { errorMessageForCode } from '../../../shared/api/errorMessages'
import type { Lease, LeaseInput, RoomDetail } from '../rentalApi'
import { missingFieldErrors } from '../rentalForm'
import { defaultEndDate } from './leaseDates'

export type LeaseField =
  | 'startDate'
  | 'endDate'
  | 'rent'
  | 'depositAmount'
  | 'occupantCount'
  | 'vehicleCount'
  | 'electricityReading'
  | 'waterReading'

export interface LeaseValues extends Readonly<Record<LeaseField, string>> {
  readonly serviceFeeIds: readonly number[]
}

export const leaseFieldOrder: readonly LeaseField[] = [
  'startDate',
  'endDate',
  'rent',
  'depositAmount',
  'occupantCount',
  'vehicleCount',
  'electricityReading',
  'waterReading',
]

export const leaseFieldByCode: Readonly<Record<string, LeaseField>> = {
  INVALID_LEASE_DATES: 'endDate',
  INVALID_RENT: 'rent',
  INVALID_DEPOSIT: 'depositAmount',
  DEPOSIT_EXCEEDED: 'depositAmount',
  INVALID_OCCUPANT_COUNT: 'occupantCount',
  INVALID_VEHICLE_COUNT: 'vehicleCount',
  INVALID_METER_READING: 'electricityReading',
}

const requiredMessages: Readonly<Partial<Record<LeaseField, string>>> = {
  startDate: 'Chọn ngày vào',
  rent: 'Nhập giá thuê',
  depositAmount: 'Nhập tiền cọc, không có thì nhập 0',
  occupantCount: 'Nhập số người',
  vehicleCount: 'Nhập số xe, không có thì nhập 0',
  electricityReading: 'Nhập số điện lúc vào',
}

// MeterReading ở máy chủ: tối đa 1 chữ số lẻ (17.5, quy tắc 8)
const readingDecimalPlaces = 1
const maxReadingScaled = 99_999_999n

/** Giá trị gợi ý khi cho thuê: giá và cọc một tháng theo giá niêm yết, hợp đồng một năm, mọi phí đang dùng. */
export function newLeaseValues(
  room: RoomDetail,
  activeFeeIds: readonly number[],
  today: string,
): LeaseValues {
  return {
    startDate: today,
    endDate: defaultEndDate(today),
    rent: String(room.rent),
    depositAmount: String(room.rent),
    occupantCount: '1',
    vehicleCount: '0',
    electricityReading: '',
    waterReading: '',
    serviceFeeIds: activeFeeIds,
  }
}

export function leaseValuesOf(lease: Lease): LeaseValues {
  return {
    startDate: lease.startDate,
    endDate: lease.endDate ?? '',
    rent: String(lease.rent),
    depositAmount: String(lease.depositAmount),
    occupantCount: String(lease.occupantCount),
    vehicleCount: String(lease.vehicleCount),
    electricityReading: formatDecimal(lease.moveInReading.electricityReading),
    waterReading: formatDecimal(lease.moveInReading.waterReading ?? ''),
    serviceFeeIds: lease.serviceFees.map((fee) => fee.id),
  }
}

/** Đổi ngày vào thì ngày hết hạn đi theo, trừ khi người dùng đã tự chọn ngày khác. */
export function withStartDate(values: LeaseValues, startDate: string): LeaseValues {
  const isEndDateSuggested =
    values.startDate !== '' && values.endDate === defaultEndDate(values.startDate)
  return isEndDateSuggested && startDate !== ''
    ? { ...values, startDate, endDate: defaultEndDate(startDate) }
    : { ...values, startDate }
}

export function leaseErrors(values: LeaseValues, isWaterMetered: boolean): FieldErrors<LeaseField> {
  const errors: FieldErrors<LeaseField> = missingFieldErrors<LeaseField>(
    values,
    isWaterMetered
      ? { ...requiredMessages, waterReading: 'Nhập số nước lúc vào' }
      : requiredMessages,
  )
  if (values.endDate !== '' && values.endDate < values.startDate) {
    errors.endDate = errorMessageForCode('INVALID_LEASE_DATES')
  }
  for (const field of readingFieldsOf(isWaterMetered)) {
    if (errors[field] === undefined && !isValidReading(values[field])) {
      errors[field] = 'Tối đa 1 số lẻ sau dấu phẩy, ví dụ 50,5'
    }
  }
  return errors
}

export function toLeaseInput(values: LeaseValues, isWaterMetered: boolean): LeaseInput {
  return {
    startDate: values.startDate,
    endDate: emptyToNull(values.endDate),
    rent: Number(values.rent),
    depositAmount: Number(values.depositAmount),
    occupantCount: Number(values.occupantCount),
    vehicleCount: Number(values.vehicleCount),
    serviceFeeIds: values.serviceFeeIds,
    electricityReading: decimalInputToApi(values.electricityReading),
    waterReading: isWaterMetered ? decimalInputToApi(values.waterReading) : null,
  }
}

function readingFieldsOf(isWaterMetered: boolean): readonly LeaseField[] {
  return isWaterMetered ? ['electricityReading', 'waterReading'] : ['electricityReading']
}

function isValidReading(typed: string): boolean {
  if (!isWellFormedNumberInput(typed)) {
    return false
  }
  const scaled = parseScaledDecimal(decimalInputToApi(typed), readingDecimalPlaces)
  return scaled !== null && scaled <= maxReadingScaled
}
