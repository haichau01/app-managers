import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import { FundField } from '../FundField'
import type { Fund } from '../rentalApi'
import { LeaseInputField } from './LeaseFields'
import { MainTenantField } from './MainTenantField'
import type { NewTenancy } from './useNewTenancy'
import './leasing.css'

interface NewTenancyFieldsProps {
  tenancy: NewTenancy
  /** Giá thuê đang gõ, gợi ý cho tiền cọc. */
  rent: string
  funds: readonly Fund[]
}

/** Khách thuê và tiền cọc ngay trong form thêm phòng (PM05). */
export function NewTenancyFields({ tenancy, rent, funds }: NewTenancyFieldsProps) {
  const { values, change, fieldErrors, inputRef, depositFund } = tenancy
  const depositAmount = values.depositAmount ?? rent

  return (
    <div className="rental-form-stack new-tenancy">
      <MainTenantField
        tenants={[]}
        tenant={undefined}
        name={values.tenantName}
        error={fieldErrors.tenant}
        inputRef={inputRef('tenant')}
        onNameChange={(tenantName) => {
          change({ tenantName })
        }}
        onPick={() => undefined}
      />
      <RequiredField
        id="tenancy-deposit"
        label="Tiền cọc"
        hint="Không có cọc thì nhập 0"
        error={fieldErrors.depositAmount}
      >
        {(describedBy) => (
          <MoneyInput
            id="tenancy-deposit"
            value={depositAmount}
            inputRef={inputRef('depositAmount')}
            describedBy={describedBy}
            isRequired
            isInvalid={fieldErrors.depositAmount !== undefined}
            onChange={(amount) => {
              change({ depositAmount: amount })
            }}
          />
        )}
      </RequiredField>
      {Number(depositAmount) > 0 && depositFund !== undefined && (
        <FundField
          label="Nhận cọc bằng"
          funds={funds.filter((fund) => fund.isActive)}
          fund={depositFund}
          onChange={tenancy.chooseFund}
        />
      )}
      <div className="rental-pair">
        <LeaseInputField
          id="tenancy-start-date"
          label="Ngày vào"
          type="date"
          value={values.startDate}
          error={fieldErrors.startDate}
          inputRef={inputRef('startDate')}
          onChange={(startDate) => {
            change({ startDate })
          }}
        />
        <LeaseInputField
          id="tenancy-electricity"
          label="Số điện hiện tại"
          inputMode="decimal"
          unit="kWh"
          value={values.electricityReading}
          error={fieldErrors.electricityReading}
          inputRef={inputRef('electricityReading')}
          onChange={(electricityReading) => {
            change({ electricityReading })
          }}
        />
        {tenancy.isWaterMetered && (
          <LeaseInputField
            id="tenancy-water"
            label="Số nước hiện tại"
            inputMode="decimal"
            unit="m³"
            value={values.waterReading}
            error={fieldErrors.waterReading}
            inputRef={inputRef('waterReading')}
            onChange={(waterReading) => {
              change({ waterReading })
            }}
          />
        )}
      </div>
    </div>
  )
}
