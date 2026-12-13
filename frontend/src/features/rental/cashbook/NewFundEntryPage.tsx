import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { ApiError } from '../../../shared/api/ApiError'
import { ResultUnknownError, sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { OptionalField } from '../../../shared/form/OptionalField'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import { UnsavedChangesPrompt } from '../../../shared/form/UnsavedChangesPrompt'
import {
  formatDate,
  instantOfVietnamDateTimeInput,
  vietnamDateOf,
  vietnamDateTimeInputOf,
} from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import {
  rentalApi,
  type Fund,
  type ManualFundEntryKind,
  type NewFundEntry,
  type RentalAccess,
} from '../rentalApi'
import { hasErrors } from '../rentalForm'
import { PropertySelect, SubmitArea } from '../RentalFormParts'
import { choicesOf } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { useFunds, useRefreshRental, useRentalAccess } from '../useRental'
import { maxFundAmount, maxFundAmountMessage } from './cashbookLimits'
import './cashbook.css'

const kindLabels: Readonly<Record<ManualFundEntryKind, string>> = {
  EXPENSE: 'Chi',
  OTHER_IN: 'Thu',
  FUND_TRANSFER: 'Chuyển quỹ',
}

// FundEntry.MaxDescriptionLength ở máy chủ
const maxDescriptionLength = 200

type EntryField = 'amount' | 'fund' | 'toProperty' | 'toFund' | 'description' | 'occurredAt'
type EntryValues = Readonly<Record<EntryField, string>>

const fieldOrder: readonly EntryField[] = [
  'amount',
  'fund',
  'toProperty',
  'toFund',
  'description',
  'occurredAt',
]

/** Phiếu thu, chi, chuyển quỹ ghi tay (PM12, PF17, PF22). Phiếu chi là chi phí của khu. */
export function NewFundEntryPage() {
  const { property } = usePropertyScope()
  const fundsQuery = useFunds(property.id)
  const accessQuery = useRentalAccess()

  return (
    <>
      <PropertyPageHeader
        title="Tạo phiếu"
        back={{ to: rentalPaths.cashbook(property.id), label: 'Sổ quỹ' }}
      />
      <ScreenStateView
        state={combineScreenStates(
          queryScreenState(fundsQuery),
          queryScreenState(accessQuery),
          (funds, access) => ({ funds, access }),
        )}
        emptyMessage=""
        onRetry={() => {
          void fundsQuery.refetch()
          void accessQuery.refetch()
        }}
      >
        {({ funds, access }) => <FundEntryForm funds={funds} access={access} />}
      </ScreenStateView>
    </>
  )
}

function FundEntryForm({ funds, access }: { funds: readonly Fund[]; access: RentalAccess }) {
  const { property, canWrite } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  // Mỗi lần mở form một mã: bấm hay gửi lại nhiều lần chỉ ghi một phiếu
  const [idempotencyKey] = useState(() => crypto.randomUUID())
  const [searchParams] = useSearchParams()
  // Nút "Chuyển quỹ" ở sổ quỹ mở thẳng loại phiếu này
  const [kind, setKind] = useState<ManualFundEntryKind>(
    searchParams.get('kind') === 'FUND_TRANSFER' ? 'FUND_TRANSFER' : 'EXPENSE',
  )
  const [initialValues] = useState<EntryValues>({
    amount: '',
    // Quỹ tiền mặt luôn đứng đầu danh sách
    fund: String(funds[0]?.id ?? ''),
    toProperty: String(property.id),
    toFund: '',
    description: '',
    occurredAt: '',
  })
  const [values, setValues] = useState(initialValues)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const amount = Number(values.amount)
  const isTransfer = kind === 'FUND_TRANSFER'
  const destinationQuery = useFunds(values.toProperty === '' ? null : Number(values.toProperty))
  const destinationFunds = destinationQuery.data ?? []
  const fund = activeFundOf(funds, values.fund)
  const toFund = isTransfer ? activeFundOf(destinationFunds, values.toFund) : undefined

  const save = useMutation({
    mutationFn: (entry: NewFundEntry) =>
      sendUntilKnown(
        () => rentalApi.createFundEntry(property.id, entry),
        () => undefined,
      ),
    onSuccess: async (created) => {
      await refresh()
      await navigate(rentalPaths.cashbook(property.id), {
        state: { notice: `Đã lưu phiếu ${created.code}` },
      })
    },
  })

  function change(next: Partial<EntryValues>) {
    setValues((current) => ({ ...current, ...next }))
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = entryErrors(kind, values, fund, toFund, new Date())
    showFieldErrors(errors)
    if (hasErrors(errors) || fund === undefined) {
      return
    }
    save.mutate({
      idempotencyKey,
      kind,
      amount,
      fundId: fund.id,
      toFundId: toFund?.id ?? null,
      description: emptyToNull(values.description),
      occurredAt:
        values.occurredAt === '' ? null : instantOfVietnamDateTimeInput(values.occurredAt),
    })
  }

  const DescriptionField = isTransfer ? OptionalField : RequiredField

  return (
    <form className="form rental-panel rental-form" noValidate onSubmit={handleSubmit}>
      <UnsavedChangesPrompt hasChanges={values !== initialValues} />
      <div className="rental-segments" role="group" aria-label="Loại phiếu">
        {choicesOf(kindLabels).map((choice) => (
          <button
            key={choice.value}
            type="button"
            aria-pressed={choice.value === kind}
            onClick={() => {
              setKind(choice.value)
            }}
          >
            {choice.label}
          </button>
        ))}
      </div>
      <RequiredField id="entry-amount" label="Số tiền" error={fieldErrors.amount}>
        {(describedBy) => (
          <MoneyInput
            id="entry-amount"
            value={values.amount}
            inputRef={inputRef('amount')}
            describedBy={describedBy}
            isRequired
            isInvalid={fieldErrors.amount !== undefined}
            onChange={(newAmount) => {
              change({ amount: newAmount })
            }}
          />
        )}
      </RequiredField>
      <FundSelect
        id="entry-fund"
        label={isTransfer ? 'Từ quỹ' : 'Quỹ'}
        funds={funds}
        value={values.fund}
        error={fieldErrors.fund}
        inputRef={inputRef('fund')}
        onChange={(fundId) => {
          change({ fund: fundId })
        }}
      />
      {isTransfer && access.isSuperAdmin && access.properties.length > 1 && (
        <PropertySelect
          id="entry-to-property"
          label="Đến nhà trọ"
          properties={access.properties}
          value={values.toProperty}
          error={fieldErrors.toProperty}
          inputRef={inputRef('toProperty')}
          onChange={(toProperty) => {
            change({ toProperty, toFund: '' })
          }}
        />
      )}
      {isTransfer && values.toProperty !== '' && destinationQuery.data === undefined && (
        <ScreenStateView
          state={queryScreenState(destinationQuery)}
          emptyMessage=""
          onRetry={() => {
            void destinationQuery.refetch()
          }}
        >
          {() => null}
        </ScreenStateView>
      )}
      {isTransfer && (values.toProperty === '' || destinationQuery.data !== undefined) && (
        <FundSelect
          id="entry-to-fund"
          label="Đến quỹ"
          funds={destinationFunds}
          value={values.toFund}
          error={fieldErrors.toFund}
          inputRef={inputRef('toFund')}
          onChange={(toFundId) => {
            change({ toFund: toFundId })
          }}
        />
      )}
      <DescriptionField
        id="entry-description"
        label="Lý do"
        hint={descriptionHintOf(kind, values.toProperty !== String(property.id))}
        error={fieldErrors.description}
      >
        {(describedBy) => (
          <input
            ref={inputRef('description')}
            id="entry-description"
            className="text-input"
            type="text"
            maxLength={maxDescriptionLength}
            value={values.description}
            aria-describedby={describedBy}
            aria-required={!isTransfer}
            aria-invalid={fieldErrors.description !== undefined}
            onChange={(event) => {
              change({ description: event.target.value })
            }}
          />
        )}
      </DescriptionField>
      <OptionalField
        id="entry-occurred-at"
        label="Thời gian"
        hint="Để trống là bây giờ. Chọn ngày trước để ghi lùi ngày."
        error={fieldErrors.occurredAt}
      >
        {(describedBy) => (
          <input
            ref={inputRef('occurredAt')}
            id="entry-occurred-at"
            className="text-input"
            type="datetime-local"
            max={vietnamDateTimeInputOf(new Date())}
            value={values.occurredAt}
            aria-describedby={describedBy}
            aria-invalid={fieldErrors.occurredAt !== undefined}
            onChange={(event) => {
              change({ occurredAt: event.target.value })
            }}
          />
        )}
      </OptionalField>
      {kind !== 'OTHER_IN' && fund !== undefined && amount > Math.max(fund.balance, 0) && (
        <p className="fund-warning">
          {fund.name} đang còn {formatMoney(fund.balance)}. Sau phiếu này quỹ sẽ âm. Vẫn lưu được.
        </p>
      )}
      <UnclearResult error={save.error} propertyId={property.id} />
      <SubmitArea
        label="Lưu phiếu"
        isPending={save.isPending}
        error={isResultUnclear(save.error) ? null : save.error}
        isReadOnly={!canWrite}
        cancelTo={rentalPaths.cashbook(property.id)}
      />
    </form>
  )
}

interface FundSelectProps {
  id: string
  label: string
  funds: readonly Fund[]
  value: string
  error: string | undefined
  inputRef: (element: HTMLElement | null) => void
  onChange: (fundId: string) => void
}

/** Chỉ chọn được quỹ đang dùng. */
function FundSelect({ id, label, funds, value, error, inputRef, onChange }: FundSelectProps) {
  return (
    <RequiredField id={id} label={label} error={error}>
      {(describedBy) => (
        <select
          ref={inputRef}
          id={id}
          className="text-input"
          value={value}
          aria-describedby={describedBy}
          aria-required="true"
          aria-invalid={error !== undefined}
          onChange={(event) => {
            onChange(event.target.value)
          }}
        >
          <option value="">Chọn quỹ</option>
          {funds
            .filter((fund) => fund.isActive)
            .map((fund) => (
              <option key={fund.id} value={String(fund.id)}>
                {fund.name}
              </option>
            ))}
        </select>
      )}
    </RequiredField>
  )
}

/**
 * Chưa rõ kết quả: bấm lại an toàn vì cùng mã chống trùng. Đã ghi với nội dung khác (sửa form sau lần gửi chưa rõ): mở
 * phiếu đã ghi.
 */
function UnclearResult({ error, propertyId }: { error: Error | null; propertyId: number }) {
  if (error instanceof ResultUnknownError) {
    return (
      <p className="form-error" role="alert">
        Chưa rõ phiếu đã lưu chưa. Kiểm tra mạng rồi bấm Lưu phiếu lần nữa, phiếu chỉ ghi một lần.
      </p>
    )
  }
  const recordedId = recordedEntryIdOf(error)
  return recordedId === null ? null : (
    <p className="form-error" role="alert">
      Phiếu đã được lưu trước đó với nội dung khác.{' '}
      <Link className="room-link" to={rentalPaths.fundEntry(propertyId, recordedId)}>
        Xem phiếu đã lưu
      </Link>
    </p>
  )
}

function isResultUnclear(error: Error | null): boolean {
  return error instanceof ResultUnknownError || recordedEntryIdOf(error) !== null
}

// IdempotencyCheck.KeyReusedCode, DocumentIdDetail ở máy chủ
function recordedEntryIdOf(error: Error | null): number | null {
  if (!(error instanceof ApiError) || error.code !== 'IDEMPOTENCY_KEY_REUSED') {
    return null
  }
  const { documentId } = error.problem
  return typeof documentId === 'number' ? documentId : null
}

function activeFundOf(funds: readonly Fund[], fundId: string): Fund | undefined {
  return funds.find((fund) => fund.isActive && String(fund.id) === fundId)
}

function descriptionHintOf(
  kind: ManualFundEntryKind,
  isToOtherProperty: boolean,
): string | undefined {
  if (kind === 'EXPENSE') {
    return 'Phiếu chi tính vào chi phí. Ví dụ: Sửa ống nước'
  }
  return kind === 'FUND_TRANSFER' && isToOtherProperty
    ? 'Quản lý của cả hai nhà trọ đều đọc được lý do này'
    : undefined
}

function entryErrors(
  kind: ManualFundEntryKind,
  values: EntryValues,
  fund: Fund | undefined,
  toFund: Fund | undefined,
  now: Date,
): FieldErrors<EntryField> {
  const errors: FieldErrors<EntryField> = {}
  if (Number(values.amount) <= 0) {
    errors.amount = 'Nhập số tiền lớn hơn 0'
  } else if (Number(values.amount) > maxFundAmount) {
    errors.amount = maxFundAmountMessage
  }
  if (fund === undefined) {
    errors.fund = 'Chọn quỹ'
  }
  if (kind !== 'FUND_TRANSFER' && values.description.trim() === '') {
    errors.description = 'Nhập lý do'
  }
  if (kind === 'FUND_TRANSFER') {
    if (values.toProperty === '') {
      errors.toProperty = 'Chọn nhà trọ nhận'
    }
    if (toFund === undefined) {
      errors.toFund = 'Chọn quỹ nhận'
    } else if (toFund.id === fund?.id) {
      errors.toFund = 'Hai quỹ phải khác nhau'
    }
  }
  const occurredAtError = occurredAtErrorOf(values.occurredAt, [fund, toFund], now)
  if (occurredAtError !== undefined) {
    errors.occurredAt = occurredAtError
  }
  return errors
}

// Không ở tương lai, không trước ngày bắt đầu của quỹ; máy chủ kiểm tra lại
function occurredAtErrorOf(
  occurredAt: string,
  funds: readonly (Fund | undefined)[],
  now: Date,
): string | undefined {
  if (occurredAt > vietnamDateTimeInputOf(now)) {
    return 'Thời gian không được ở tương lai'
  }
  const date = occurredAt === '' ? vietnamDateOf(now) : occurredAt.slice(0, 10)
  const startedLater = funds.find((fund) => fund !== undefined && date < fund.startDate)
  return (
    startedLater &&
    `Không ghi trước ngày bắt đầu của ${startedLater.name} (${formatDate(startedLater.startDate)})`
  )
}
