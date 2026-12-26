import { useState } from 'react'
import type { ApiError } from '../../../shared/api/ApiError'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import type { Fund, NewLease, Property, ServiceFee } from '../rentalApi'
import { hasErrors, serverFieldErrors } from '../rentalForm'
import {
  leaseErrors,
  leaseFieldByCode,
  leaseFieldOrder,
  newLeaseValues,
  toLeaseInput,
  type LeaseField,
  type LeaseValues,
} from './leaseForm'

type TenancyField = 'tenant' | LeaseField

interface TenancyValues {
  readonly tenantName: string
  /** null: gợi ý bằng giá thuê đang gõ. */
  readonly depositAmount: string | null
  readonly startDate: string
  readonly electricityReading: string
  readonly waterReading: string
}

interface TenancySources {
  readonly settings: Property | undefined
  readonly fees: readonly ServiceFee[] | undefined
  readonly funds: readonly Fund[] | undefined
}

/**
 * Khách thuê ghi cùng lúc thêm phòng (PM05): chỉ hỏi tên, tiền cọc, ngày vào và số điện. Còn lại lấy như cho thuê bình thường:
 * một người, không xe, mọi phí đang dùng, nhận đủ cọc ngay.
 */
export function useNewTenancy({ settings, fees, funds }: TenancySources) {
  // Mỗi lần mở form một mã: bấm lại nhiều lần chỉ ghi một lần cho thuê
  const [idempotencyKey] = useState(() => crypto.randomUUID())
  const [values, setValues] = useState<TenancyValues>(() => ({
    tenantName: '',
    depositAmount: null,
    startDate: vietnamDateOf(new Date()),
    electricityReading: '',
    waterReading: '',
  }))
  const [chosenFund, setChosenFund] = useState<Fund>()
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors<TenancyField>([
    'tenant',
    ...leaseFieldOrder,
  ])
  const isWaterMetered = settings?.waterPricing === 'PER_CUBIC_METER'
  const depositFund = chosenFund ?? funds?.find((fund) => fund.isActive)

  function leaseValuesFor(rent: number): LeaseValues {
    const { startDate, electricityReading, waterReading } = values
    const activeFeeIds = (fees ?? []).filter((fee) => fee.isActive).map((fee) => fee.id)
    return {
      ...newLeaseValues(rent, activeFeeIds, startDate),
      depositAmount: values.depositAmount ?? String(rent),
      electricityReading,
      waterReading,
    }
  }

  return {
    values,
    change: (changes: Partial<TenancyValues>) => {
      setValues({ ...values, ...changes })
    },
    isWaterMetered,
    depositFund,
    chooseFund: setChosenFund,
    fieldErrors,
    inputRef,
    /** @returns Có gửi được không; ô sai thì hiện lỗi. */
    validate: (): boolean => {
      const errors = {
        // Giá thuê kiểm tra ở form phòng
        ...leaseErrors(leaseValuesFor(0), isWaterMetered),
        ...(values.tenantName.trim() === '' && { tenant: 'Nhập tên khách' }),
      }
      showFieldErrors(errors)
      return !hasErrors(errors) && settings !== undefined && fees !== undefined
    },
    showServerError: (error: ApiError) => {
      showFieldErrors(serverFieldErrors(error, leaseFieldByCode) ?? {})
    },
    toLease: (rent: number): NewLease => {
      const lease = toLeaseInput(leaseValuesFor(rent), isWaterMetered)
      return {
        ...lease,
        idempotencyKey,
        mainTenantId: null,
        mainTenantName: values.tenantName,
        depositReceived: lease.depositAmount,
        depositFundId: lease.depositAmount > 0 ? (depositFund?.id ?? null) : null,
        depositOccurredAt: null,
      }
    },
  }
}

export type NewTenancy = ReturnType<typeof useNewTenancy>
