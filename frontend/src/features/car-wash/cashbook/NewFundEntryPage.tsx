import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { PageHeader } from '../../../shared/PageHeader'
import { Link, useNavigate } from 'react-router'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { showFieldErrorsInForm } from '../../../shared/form/showFieldErrorsInForm'
import { ResultUnknownError, sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import {
  formatDate,
  instantOfVietnamDateTimeInput,
  vietnamDateOf,
  vietnamDateTimeInputOf,
} from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { OptionalField } from '../../../shared/form/OptionalField'
import { RequiredField } from '../../../shared/form/RequiredField'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import {
  cashbookApi,
  type CashbookBalances,
  type ExpenseTypeSummary,
  type FundBalanceSummary,
  type FundEntryRequest,
  type ManualFundEntryKind,
} from './cashbookApi'
import { newStockDocumentPath } from '../inventory/inventoryPaths'
import { fundEntryKindLabel } from './cashbookLabels'
import { maxCashbookAmount } from './cashbookLimits'
import { cashbookPath, fundEntryDetailPath } from './cashbookPaths'
import { ExpenseTypeSheet } from './ExpenseTypeSheet'
import { useBalances, useExpenseTypes, useRefreshFundEntries } from './useCashbook'
import './cashbook.css'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { UnsavedChangesPrompt } from '../../../shared/form/UnsavedChangesPrompt'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'

const manualKinds: readonly ManualFundEntryKind[] = ['OTHER_IN', 'OTHER_OUT', 'FUND_TRANSFER']

// FundEntry.MaxDescriptionLength ở máy chủ
const maxDescriptionLength = 200

// IdempotencyCheck.DocumentIdDetail ở máy chủ: phiếu đã ghi bằng mã chống trùng này
const keyReusedCode = 'IDEMPOTENCY_KEY_REUSED'
const recordedDocumentIdField = 'documentId'

/** M14: phiếu thu, chi, chuyển quỹ làm tay (F27, F28), chỉ chủ tiệm. Quỹ, số dư lấy theo hôm nay. */
export function NewFundEntryPage() {
  const today = vietnamDateOf(new Date())
  const balancesQuery = useBalances(today, today)
  const expenseTypesQuery = useExpenseTypes()
  const state = combineScreenStates(
    queryScreenState(balancesQuery),
    queryScreenState(expenseTypesQuery),
    (balances, expenseTypes) => ({ balances, expenseTypes }),
  )
  return (
    <div className="cashbook-form-page">
      <PageHeader title="Tạo phiếu" back={{ to: cashbookPath, label: 'Sổ quỹ' }} />
      <ScreenStateView
        state={state}
        emptyMessage=""
        onRetry={() => {
          void balancesQuery.refetch()
          void expenseTypesQuery.refetch()
        }}
      >
        {({ balances, expenseTypes }) => (
          <FundEntryForm balances={balances} expenseTypes={expenseTypes} />
        )}
      </ScreenStateView>
    </div>
  )
}

interface FormValues {
  readonly kind: ManualFundEntryKind
  readonly amountDigits: string
  readonly fundId: number | null
  readonly toFundId: number | null
  readonly expenseTypeId: number | null
  readonly description: string
  /** Trống là bây giờ; có là ghi lùi ngày, giờ Việt Nam dạng "2026-12-01T13:46". */
  readonly occurredAt: string
}

type FieldName = 'amount' | 'fund' | 'toFund' | 'expenseType' | 'description' | 'occurredAt'
type FormErrors = Partial<Record<FieldName, string>>

function FundEntryForm({
  balances,
  expenseTypes,
}: {
  balances: CashbookBalances
  expenseTypes: readonly ExpenseTypeSummary[]
}) {
  // Chỉ chọn quỹ đang dùng (T43)
  const activeFunds = balances.funds.filter((item) => item.fund.isActive)
  const cashFund = activeFunds.find((item) => item.fund.kind === 'CASH')
  // Mỗi lần mở form một mã: bấm hay gửi lại nhiều lần chỉ ghi một phiếu (M14)
  const [idempotencyKey] = useState(() => crypto.randomUUID())
  const isOnline = useOnlineStatus()
  const [startValues] = useState<FormValues>({
    kind: 'OTHER_OUT',
    amountDigits: '',
    fundId: cashFund?.fund.id ?? activeFunds[0]?.fund.id ?? null,
    toFundId: null,
    expenseTypeId: null,
    description: '',
    occurredAt: '',
  })
  const [values, setValues] = useState(startValues)
  const [errors, setErrors] = useState<FormErrors>({})
  const [isChecking, setIsChecking] = useState(false)
  const navigate = useNavigate()
  const refresh = useRefreshFundEntries()
  const save = useMutation({
    mutationFn: (request: FundEntryRequest) =>
      sendUntilKnown(
        () => cashbookApi.createFundEntry(request),
        () => {
          setIsChecking(true)
        },
      ),
    onSettled: () => {
      setIsChecking(false)
    },
    onSuccess: async (created) => {
      await refresh()
      await navigate(cashbookPath, { state: { notice: `Đã lưu phiếu ${created.code}` } })
    },
  })
  const isTransfer = values.kind === 'FUND_TRANSFER'
  const fund = activeFunds.find((item) => item.fund.id === values.fundId)
  const toFund = activeFunds.find((item) => item.fund.id === values.toFundId)

  function change(next: Partial<FormValues>) {
    setValues((current) => ({ ...current, ...next }))
  }

  return (
    <form
      className="form"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        const nextErrors = validate(values, fund, toFund, new Date())
        showFieldErrorsInForm(event.currentTarget, () => {
          setErrors(nextErrors)
        })
        if (Object.keys(nextErrors).length > 0 || fund === undefined) {
          return
        }
        save.mutate(toRequest(values, idempotencyKey, fund.fund.id, toFund?.fund.id ?? null))
      }}
    >
      <UnsavedChangesPrompt hasChanges={values !== startValues} />
      <div className="filter-buttons filter-segments" role="group" aria-label="Loại phiếu">
        {manualKinds.map((kind) => (
          <button
            key={kind}
            type="button"
            className="filter-button"
            aria-pressed={kind === values.kind}
            onClick={() => {
              change({ kind })
            }}
          >
            {kindButtonLabel(kind)}
          </button>
        ))}
      </div>
      <div className="main-amount">
        <RequiredField id="entry-amount" label="Số tiền" error={errors.amount}>
          {(describedBy) => (
            <MoneyInput
              id="entry-amount"
              value={values.amountDigits}
              describedBy={describedBy}
              isRequired
              isInvalid={errors.amount !== undefined}
              onChange={(amountDigits) => {
                change({ amountDigits })
              }}
            />
          )}
        </RequiredField>
      </div>
      <FundSelect
        id="entry-fund"
        label={isTransfer ? 'Từ quỹ' : 'Quỹ'}
        funds={activeFunds}
        value={values.fundId}
        error={errors.fund}
        onChange={(fundId) => {
          change({ fundId })
        }}
      />
      {isTransfer && (
        <FundSelect
          id="entry-to-fund"
          label="Đến quỹ"
          funds={activeFunds}
          value={values.toFundId}
          error={errors.toFund}
          onChange={(toFundId) => {
            change({ toFundId })
          }}
        />
      )}
      {values.kind === 'OTHER_OUT' && (
        <ExpenseTypeField
          expenseTypes={expenseTypes}
          value={values.expenseTypeId}
          error={errors.expenseType}
          onChange={(expenseTypeId) => {
            change({ expenseTypeId })
          }}
        />
      )}
      <DescriptionField
        kind={values.kind}
        value={values.description}
        error={errors.description}
        onChange={(description) => {
          change({ description })
        }}
      />
      <OptionalField
        id="entry-occurred-at"
        label="Thời gian"
        hint="Để trống là bây giờ. Chọn ngày trước để ghi lùi ngày."
        error={errors.occurredAt}
      >
        {(describedBy) => (
          <input
            id="entry-occurred-at"
            className="text-input"
            type="datetime-local"
            max={vietnamDateTimeInputOf(new Date())}
            value={values.occurredAt}
            aria-describedby={describedBy}
            aria-invalid={errors.occurredAt !== undefined}
            onChange={(event) => {
              change({ occurredAt: event.target.value })
            }}
          />
        )}
      </OptionalField>
      <EntryWarnings values={values} fund={fund} />
      <SaveError error={save.error} />
      <OfflineSaveNote isOnline={isOnline} />
      <button
        type="submit"
        className="button-primary full-width sticky-action"
        disabled={!isOnline || save.isPending}
      >
        {savingLabel(save.isPending, isChecking)}
      </button>
    </form>
  )
}

interface FundSelectProps {
  id: string
  label: string
  funds: readonly FundBalanceSummary[]
  value: number | null
  error: string | undefined
  onChange: (fundId: number | null) => void
}

function FundSelect({ id, label, funds, value, error, onChange }: FundSelectProps) {
  return (
    <RequiredField id={id} label={label} error={error}>
      {(describedBy) => (
        <select
          id={id}
          className="text-input"
          value={value ?? ''}
          aria-describedby={describedBy}
          aria-required
          aria-invalid={error !== undefined}
          onChange={(event) => {
            onChange(event.target.value === '' ? null : Number(event.target.value))
          }}
        >
          <option value="">Chọn quỹ</option>
          {funds.map((item) => (
            <option key={item.fund.id} value={item.fund.id}>
              {item.fund.name} (còn {formatMoney(item.balance.closing)})
            </option>
          ))}
        </select>
      )}
    </RequiredField>
  )
}

interface ExpenseTypeFieldProps {
  expenseTypes: readonly ExpenseTypeSummary[]
  value: number | null
  error: string | undefined
  onChange: (expenseTypeId: number | null) => void
}

/** Loại chi (F52): chọn loại đang dùng, hoặc thêm loại mới ngay tại đây rồi chọn luôn loại đó. */
function ExpenseTypeField({ expenseTypes, value, error, onChange }: ExpenseTypeFieldProps) {
  const [isAdding, setIsAdding] = useState(false)
  return (
    <>
      <RequiredField id="entry-expense-type" label="Loại chi" error={error}>
        {(describedBy) => (
          <select
            id="entry-expense-type"
            className="text-input"
            value={value ?? ''}
            aria-describedby={describedBy}
            aria-required
            aria-invalid={error !== undefined}
            onChange={(event) => {
              onChange(event.target.value === '' ? null : Number(event.target.value))
            }}
          >
            <option value="">Chọn loại chi</option>
            {expenseTypes
              .filter((type) => type.isActive)
              .map((type) => (
                <option key={type.id} value={type.id}>
                  {type.name}
                </option>
              ))}
          </select>
        )}
      </RequiredField>
      <p className="note expense-type-note">
        Mua hàng để bán (nước hoa, nhớt, phụ tùng): dùng{' '}
        <Link to={newStockDocumentPath('PURCHASE')}>Nhập hàng</Link> và chọn quỹ đã trả tiền. Đừng
        ghi thêm phiếu chi, để khỏi tính hai lần.
      </p>
      <button
        type="button"
        className="button button-dashed expense-type-add"
        onClick={() => {
          setIsAdding(true)
        }}
      >
        + Thêm loại chi
      </button>
      {isAdding && (
        <ExpenseTypeSheet
          type={null}
          onSaved={onChange}
          onClose={() => {
            setIsAdding(false)
          }}
        />
      )}
    </>
  )
}

interface DescriptionFieldProps {
  kind: ManualFundEntryKind
  value: string
  error: string | undefined
  onChange: (description: string) => void
}

/**
 * Tối đa 200 ký tự. Phiếu thu bắt buộc có lý do. Chi và chuyển quỹ để trống được: máy chủ ghi tên loại chi, hoặc "Chuyển từ
 * ... sang ...".
 */
function DescriptionField({ kind, value, error, onChange }: DescriptionFieldProps) {
  const isRequired = kind === 'OTHER_IN'
  const Field = isRequired ? RequiredField : OptionalField
  return (
    <Field id="entry-description" label={kind === 'OTHER_OUT' ? 'Ghi chú' : 'Lý do'} error={error}>
      {(describedBy) => (
        <input
          id="entry-description"
          className="text-input"
          type="text"
          maxLength={maxDescriptionLength}
          value={value}
          aria-describedby={describedBy}
          aria-required={isRequired}
          aria-invalid={error !== undefined}
          onChange={(event) => {
            onChange(event.target.value)
          }}
        />
      )}
    </Field>
  )
}

/** M14: chi làm quỹ âm thì cảnh báo, vẫn cho lưu; ghi lùi ngày thì báo số dư sau đó sẽ đổi. */
function EntryWarnings({
  values,
  fund,
}: {
  values: FormValues
  fund: FundBalanceSummary | undefined
}) {
  const amount = BigInt(values.amountDigits === '' ? '0' : values.amountDigits)
  const isMoneyOut = values.kind !== 'OTHER_IN'
  const makesFundNegative =
    isMoneyOut && fund !== undefined && amount > 0n && BigInt(fund.balance.closing) - amount < 0n
  const isBackdated =
    values.occurredAt !== '' && values.occurredAt.slice(0, 10) < vietnamDateOf(new Date())
  return (
    <>
      {makesFundNegative && (
        <p className="cashbook-warning">
          {fund.fund.name} đang còn {formatMoney(fund.balance.closing)}. Sau phiếu này quỹ sẽ âm.
          Vẫn lưu được.
        </p>
      )}
      {isBackdated && <p className="cashbook-warning">Số dư từ ngày này trở đi sẽ thay đổi.</p>}
    </>
  )
}

/**
 * Lỗi khi lưu. Chưa rõ kết quả: bấm lại an toàn vì cùng mã chống trùng. Mã đã ghi phiếu với nội dung khác (vì đã sửa
 * form sau lần gửi chưa rõ): mở phiếu đã ghi (N31).
 */
function SaveError({ error }: { error: Error | null }) {
  if (error === null) {
    return null
  }
  if (error instanceof ResultUnknownError) {
    return (
      <p className="form-error" role="alert">
        Chưa rõ phiếu đã lưu chưa. Kiểm tra mạng rồi bấm Lưu phiếu lần nữa, phiếu chỉ ghi một lần.
      </p>
    )
  }
  const recordedId = recordedDocumentIdOf(error)
  if (recordedId !== null) {
    return (
      <p className="form-error" role="alert">
        Phiếu đã được lưu trước đó với nội dung khác.{' '}
        <Link to={fundEntryDetailPath(recordedId)}>Xem phiếu đã lưu</Link>
      </p>
    )
  }
  return (
    <p className="form-error" role="alert">
      {errorMessageOf(error)}
    </p>
  )
}

function recordedDocumentIdOf(error: Error): number | null {
  if (!(error instanceof ApiError) || error.code !== keyReusedCode) {
    return null
  }
  const documentId = error.problem[recordedDocumentIdField]
  return typeof documentId === 'number' ? documentId : null
}

function validate(
  values: FormValues,
  fund: FundBalanceSummary | undefined,
  toFund: FundBalanceSummary | undefined,
  now: Date,
): FormErrors {
  const errors: FormErrors = {}
  const amount = Number(values.amountDigits === '' ? '0' : values.amountDigits)
  if (amount <= 0 || amount > maxCashbookAmount) {
    errors.amount = 'Số tiền lớn hơn 0, tối đa 999.999.999.999đ'
  }
  if (fund === undefined) {
    errors.fund = 'Chọn quỹ'
  }
  if (values.kind === 'FUND_TRANSFER') {
    const toFundError = toFundErrorOf(fund, toFund)
    if (toFundError !== '') {
      errors.toFund = toFundError
    }
  }
  if (values.kind === 'OTHER_OUT' && values.expenseTypeId === null) {
    errors.expenseType = 'Chọn loại chi'
  }
  if (values.kind === 'OTHER_IN' && values.description.trim() === '') {
    errors.description = 'Nhập lý do'
  }
  // Quỹ đến chọn từ lúc còn là Chuyển quỹ vẫn giữ trong form; phiếu khác không đụng tới quỹ đó
  const entryFunds = values.kind === 'FUND_TRANSFER' ? [fund, toFund] : [fund]
  const occurredAtError = occurredAtErrorOf(values.occurredAt, entryFunds, now)
  if (occurredAtError !== '') {
    errors.occurredAt = occurredAtError
  }
  return errors
}

function toFundErrorOf(
  fund: FundBalanceSummary | undefined,
  toFund: FundBalanceSummary | undefined,
): string {
  if (toFund === undefined) {
    return 'Chọn quỹ nhận'
  }
  return toFund.fund.id === fund?.fund.id ? 'Hai quỹ phải khác nhau' : ''
}

// Không ở tương lai, không trước ngày bắt đầu của quỹ (M14)
function occurredAtErrorOf(
  occurredAt: string,
  funds: readonly (FundBalanceSummary | undefined)[],
  now: Date,
): string {
  if (occurredAt === '') {
    return ''
  }
  if (occurredAt > vietnamDateTimeInputOf(now)) {
    return 'Thời gian không được ở tương lai'
  }
  const date = occurredAt.slice(0, 10)
  const startedLater = funds.find((item) => item !== undefined && date < item.fund.startDate)
  return startedLater === undefined
    ? ''
    : `Không ghi trước ngày bắt đầu của ${startedLater.fund.name} (${formatDate(startedLater.fund.startDate)})`
}

function toRequest(
  values: FormValues,
  idempotencyKey: string,
  fundId: number,
  toFundId: number | null,
): FundEntryRequest {
  const description = values.description.trim()
  return {
    idempotencyKey,
    kind: values.kind,
    amount: Number(values.amountDigits),
    fundId,
    toFundId: values.kind === 'FUND_TRANSFER' ? toFundId : null,
    expenseTypeId: values.kind === 'OTHER_OUT' ? values.expenseTypeId : null,
    description: description === '' ? null : description,
    occurredAt: values.occurredAt === '' ? null : instantOfVietnamDateTimeInput(values.occurredAt),
  }
}

// Nút loại phiếu ngắn gọn theo M14: Thu / Chi / Chuyển quỹ
function kindButtonLabel(kind: ManualFundEntryKind): string {
  switch (kind) {
    case 'OTHER_IN':
      return 'Thu'
    case 'OTHER_OUT':
      return 'Chi'
    case 'FUND_TRANSFER':
      return fundEntryKindLabel(kind)
  }
}

function savingLabel(isPending: boolean, isChecking: boolean): string {
  if (!isPending) {
    return 'Lưu phiếu'
  }
  return isChecking ? 'Đang kiểm tra kết quả...' : 'Đang lưu...'
}
