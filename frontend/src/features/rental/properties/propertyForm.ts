import { emptyToNull } from '../../../shared/form/emptyToNull'
import type { Property, PropertySettings, WaterPricing } from '../rentalApi'

/** Các ô có thể báo lỗi của form khu, theo thứ tự trên màn. */
export type PropertyField =
  'code' | 'name' | 'address' | 'electricityPrice' | 'waterPrice' | 'billingDay'

export const propertyFieldOrder: readonly PropertyField[] = [
  'name',
  'code',
  'address',
  'electricityPrice',
  'billingDay',
  'waterPrice',
]

/** Giá trị đang gõ. Mã khu chỉ đặt một lần khi thêm khu. */
export type PropertyFormValues = Record<PropertyField, string> & {
  readonly waterPricing: WaterPricing
}

export const emptyPropertyValues: PropertyFormValues = {
  code: '',
  name: '',
  address: '',
  electricityPrice: '',
  // Cách thu hay dùng nhất: mỗi phòng một số tiền cố định, không phải chốt đồng hồ nước
  waterPricing: 'PER_ROOM',
  waterPrice: '100000',
  billingDay: '',
}

export const requiredPropertyMessages = {
  name: 'Nhập tên nhà trọ',
  electricityPrice: 'Nhập giá điện',
  waterPrice: 'Nhập giá nước',
} as const

export const propertyFieldByCode: Readonly<Record<string, PropertyField>> = {
  PROPERTY_CODE_TAKEN: 'code',
  INVALID_PROPERTY_CODE: 'code',
  INVALID_NAME: 'name',
  INVALID_ADDRESS: 'address',
  INVALID_ELECTRICITY_PRICE: 'electricityPrice',
  INVALID_WATER_PRICE: 'waterPrice',
  INVALID_BILLING_DAY: 'billingDay',
}

export function propertyValuesOf(property: Property): PropertyFormValues {
  return {
    code: property.code,
    name: property.name,
    address: property.address ?? '',
    electricityPrice: String(property.electricityPrice),
    waterPricing: property.waterPricing,
    waterPrice: String(property.waterPrice),
    billingDay: property.billingDay === null ? '' : String(property.billingDay),
  }
}

export function toPropertySettings(values: PropertyFormValues): PropertySettings {
  return {
    name: values.name,
    address: emptyToNull(values.address),
    electricityPrice: Number(values.electricityPrice),
    waterPricing: values.waterPricing,
    waterPrice: Number(values.waterPrice),
    billingDay: values.billingDay === '' ? null : Number(values.billingDay),
  }
}
