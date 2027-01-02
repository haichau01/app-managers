import { DeleteRentalItem } from '../DeleteRentalItem'
import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { OptionalField } from '../../../shared/form/OptionalField'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { Sheet } from '../../../shared/sheet/Sheet'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type Fund } from '../rentalApi'
import { errorOutsideFields, hasErrors, missingFieldErrors, serverFieldErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { useRefreshRental } from '../useRental'
import { maxFundAmount, maxFundAmountMessage } from './cashbookLimits'
import './cashbook.css'

// Fund.MaxNameLength, MaxBankNameLength, MaxAccountNumberLength ở máy chủ
const maxNameLength = 50
const maxBankNameLength = 100
const maxAccountNumberLength = 30

type FundField = 'name' | 'openingBalance' | 'startDate'
type FundValues = Readonly<Record<FundField | 'bankName' | 'accountNumber', string>>

const fieldOrder: readonly FundField[] = ['name', 'openingBalance', 'startDate']

const fieldByErrorCode: Readonly<Record<string, FundField>> = {
  INVALID_NAME: 'name',
  FUND_NAME_TAKEN: 'name',
  INVALID_OPENING_BALANCE: 'openingBalance',
  INVALID_FUND_START_DATE: 'startDate',
}

interface FundSheetProps {
  /** Bỏ trống khi thêm tài khoản ngân hàng mới. */
  fund?: Fund
  onClose: () => void
}

/** Thêm, sửa một quỹ của khu (PF22). Quỹ tiền mặt chỉ sửa được số dư ban đầu và ngày bắt đầu. */
export function FundSheet({ fund, onClose }: FundSheetProps) {
  const { property, canWrite } = usePropertyScope()
  const refresh = useRefreshRental()
  const today = vietnamDateOf(new Date())
  const isBankAccount = fund?.kind !== 'CASH'
  const [values, setValues] = useState<FundValues>({
    name: fund?.name ?? '',
    bankName: fund?.bankName ?? '',
    accountNumber: fund?.accountNumber ?? '',
    openingBalance: String(Math.abs(fund?.openingBalance ?? 0)),
    startDate: fund?.startDate ?? today,
  })
  const [isNegative, setIsNegative] = useState((fund?.openingBalance ?? 0) < 0)
  const [isActive, setIsActive] = useState(fund?.isActive ?? true)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)

  const save = useMutation({
    mutationFn: () => {
      const amount = Number(values.openingBalance)
      const input = {
        name: values.name,
        bankName: emptyToNull(values.bankName),
        accountNumber: emptyToNull(values.accountNumber),
        openingBalance: isNegative ? -amount : amount,
        startDate: values.startDate,
        isActive,
      }
      return fund
        ? rentalApi.updateFund(property.id, fund.id, input)
        : rentalApi.createBankAccount(property.id, input)
    },
    onSuccess: async () => {
      await refresh()
      onClose()
    },
    onError: (error) => {
      showFieldErrors(serverFieldErrors(error, fieldByErrorCode) ?? {})
    },
  })

  function change(next: Partial<FundValues>) {
    setValues((current) => ({ ...current, ...next }))
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = fundErrors(values, today)
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      save.mutate()
    }
  }

  return (
    <Sheet
      title={fund ? fund.name : 'Thêm tài khoản'}
      onClose={() => {
        // Đang gửi thì không đóng: đóng rồi máy chủ báo lỗi thì không ai thấy
        if (!save.isPending) {
          onClose()
        }
      }}
    >
      <form className="form" noValidate onSubmit={handleSubmit}>
        {isBankAccount && (
          <>
            <RequiredField
              id="fund-name"
              label="Tên gợi nhớ"
              hint="Ví dụ: Vietcombank"
              error={fieldErrors.name}
            >
              {(describedBy) => (
                <input
                  ref={inputRef('name')}
                  id="fund-name"
                  className="text-input"
                  type="text"
                  maxLength={maxNameLength}
                  autoComplete="off"
                  value={values.name}
                  aria-describedby={describedBy}
                  aria-required="true"
                  aria-invalid={fieldErrors.name !== undefined}
                  onChange={(event) => {
                    change({ name: event.target.value })
                  }}
                />
              )}
            </RequiredField>
            <OptionalField id="fund-bank-name" label="Tên ngân hàng">
              {(describedBy) => (
                <input
                  id="fund-bank-name"
                  className="text-input"
                  type="text"
                  maxLength={maxBankNameLength}
                  value={values.bankName}
                  aria-describedby={describedBy}
                  onChange={(event) => {
                    change({ bankName: event.target.value })
                  }}
                />
              )}
            </OptionalField>
            <OptionalField id="fund-account-number" label="Số tài khoản">
              {(describedBy) => (
                <input
                  id="fund-account-number"
                  className="text-input"
                  type="text"
                  inputMode="numeric"
                  maxLength={maxAccountNumberLength}
                  value={values.accountNumber}
                  aria-describedby={describedBy}
                  onChange={(event) => {
                    change({ accountNumber: event.target.value })
                  }}
                />
              )}
            </OptionalField>
          </>
        )}
        {fund && (
          <p className="fund-warning">
            Sửa số dư ban đầu thì số dư hiện tại của quỹ sẽ thay đổi theo.
          </p>
        )}
        <RequiredField
          id="fund-opening-balance"
          label="Số dư ban đầu"
          hint="Số tiền có trong quỹ lúc bắt đầu ghi sổ"
          error={fieldErrors.openingBalance}
        >
          {(describedBy) => (
            <MoneyInput
              id="fund-opening-balance"
              value={values.openingBalance}
              inputRef={inputRef('openingBalance')}
              describedBy={describedBy}
              isRequired
              isInvalid={fieldErrors.openingBalance !== undefined}
              onChange={(openingBalance) => {
                change({ openingBalance })
              }}
            />
          )}
        </RequiredField>
        <label className="switch">
          <input
            type="checkbox"
            checked={isNegative}
            onChange={(event) => {
              setIsNegative(event.target.checked)
            }}
          />
          Số âm (quỹ đang thiếu tiền)
        </label>
        <RequiredField id="fund-start-date" label="Ngày bắt đầu" error={fieldErrors.startDate}>
          {(describedBy) => (
            <input
              ref={inputRef('startDate')}
              id="fund-start-date"
              className="text-input"
              type="date"
              max={today}
              value={values.startDate}
              aria-describedby={describedBy}
              aria-required="true"
              aria-invalid={fieldErrors.startDate !== undefined}
              onChange={(event) => {
                change({ startDate: event.target.value })
              }}
            />
          )}
        </RequiredField>
        {fund && isBankAccount && (
          <label className="switch">
            <input
              type="checkbox"
              checked={isActive}
              onChange={(event) => {
                setIsActive(event.target.checked)
              }}
            />
            Đang dùng
          </label>
        )}
        <SubmitArea
          label="Lưu"
          isPending={save.isPending}
          error={errorOutsideFields(save.error, fieldByErrorCode)}
          isReadOnly={!canWrite}
        />
      </form>
      {fund && isBankAccount && canWrite && (
        <DeleteRentalItem
          kind="FUND"
          entityId={fund.id}
          label="Xoá tài khoản"
          name={fund.name}
          onDeleted={onClose}
        />
      )}
    </Sheet>
  )
}

function fundErrors(values: FundValues, today: string): FieldErrors<FundField> {
  const errors = missingFieldErrors<FundField>(values, {
    name: 'Nhập tên gợi nhớ',
    openingBalance: 'Nhập số dư, không có thì ghi 0',
    startDate: 'Chọn ngày bắt đầu',
  })
  if (Number(values.openingBalance) > maxFundAmount) {
    errors.openingBalance = maxFundAmountMessage
  }
  if (values.startDate > today) {
    errors.startDate = 'Ngày bắt đầu không được ở tương lai'
  }
  return errors
}
