import type { RoomStatus, ServiceFeeBasis, WaterPricing } from './rentalApi'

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

/** Các giá trị theo đúng thứ tự khai ở bảng chữ, để vẽ các lựa chọn. */
export function choicesOf<TValue extends string>(
  labels: Readonly<Record<TValue, string>>,
): readonly { readonly value: TValue; readonly label: string }[] {
  return (Object.entries(labels) as [TValue, string][]).map(([value, label]) => ({ value, label }))
}
