import { useMutation, useQuery } from '@tanstack/react-query'
import { useId, useState, type SubmitEvent } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { UnsavedChangesPrompt } from '../../../shared/form/UnsavedChangesPrompt'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import {
  rentalApi,
  type Fund,
  type NewLease,
  type Property,
  type RoomDetail,
  type ServiceFee,
  type TenantSummary,
} from '../rentalApi'
import { errorOutsideFields, hasErrors, serverFieldErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useFunds, useRefreshRental, useRoom } from '../useRental'
import { FundField } from '../FundField'
import { occurredAtErrorOf, occurredAtToApi } from '../occurredAt'
import { OccurredAtField } from '../OccurredAtField'
import { LeaseFields } from './LeaseFields'
import {
  leaseErrors,
  leaseFieldByCode,
  leaseFieldOrder,
  newLeaseValues,
  toLeaseInput,
  type LeaseField,
  type LeaseValues,
} from './leaseForm'
import { LeaseSummary } from './LeaseSummary'
import './leasing.css'
import { MainTenantField } from './MainTenantField'
import { TenantForm } from './TenantForm'
import { unclearResultMessageOf } from './unclearResult'

// Bước thêm khách mới nằm trên cùng trang để các ô hợp đồng đã gõ còn nguyên; nút Back của máy quay về đúng form
const stepParam = 'step'
const newTenantStep = 'new-tenant'

interface LeaseFormData {
  readonly room: RoomDetail
  readonly property: Property
  readonly fees: readonly ServiceFee[]
  readonly funds: readonly Fund[]
  readonly tenants: readonly TenantSummary[]
}

/** PM07: cho thuê một phòng trống và nhận cọc (PF09, PF10). */
export function LeaseCreatePage() {
  const { property } = usePropertyScope()
  const { roomId = '' } = useParams()
  const roomQuery = useRoom(property.id, roomId)
  const propertyQuery = useQuery({
    queryKey: rentalQueryKeys.property(property.id),
    queryFn: ({ signal }) => rentalApi.getProperty(property.id, signal),
  })
  const feesQuery = useQuery({
    queryKey: rentalQueryKeys.serviceFees(property.id),
    queryFn: ({ signal }) => rentalApi.listServiceFees(property.id, signal),
  })
  const fundsQuery = useFunds(property.id)
  const tenantsQuery = useQuery({
    queryKey: rentalQueryKeys.tenants(property.id),
    queryFn: ({ signal }) => rentalApi.listTenants(property.id, signal),
  })
  const queries = [roomQuery, propertyQuery, feesQuery, fundsQuery, tenantsQuery]
  const settingsState = combineScreenStates(
    queryScreenState(propertyQuery),
    queryScreenState(feesQuery),
    (settings, fees) => ({ property: settings, fees }),
  )
  const peopleAndFundsState = combineScreenStates(
    queryScreenState(fundsQuery),
    queryScreenState(tenantsQuery),
    (funds, tenants) => ({ funds, tenants }),
  )
  const state = combineScreenStates(
    queryScreenState(roomQuery),
    combineScreenStates(settingsState, peopleAndFundsState, (settings, peopleAndFunds) => ({
      ...settings,
      ...peopleAndFunds,
    })),
    (room, rest): LeaseFormData => ({ room, ...rest }),
  )

  return (
    <>
      {state.kind !== 'ready' && (
        <PropertyPageHeader title="Tạo hợp đồng" back={{ to: '../..', label: 'Phòng' }} />
      )}
      <ScreenStateView
        state={state}
        emptyMessage=""
        onRetry={() => {
          for (const query of queries) {
            void query.refetch()
          }
        }}
      >
        {(data) => <LeaseCreateForm {...data} />}
      </ScreenStateView>
    </>
  )
}

function LeaseCreateForm({ room, property, fees, funds, tenants }: LeaseFormData) {
  const { canWrite } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const formId = useId()
  const [searchParams, setSearchParams] = useSearchParams()
  const activeFunds = funds.filter((fund) => fund.isActive)
  const activeFees = fees.filter((fee) => fee.isActive)
  // Mỗi lần mở form một mã: bấm hay gửi lại nhiều lần chỉ ghi một hợp đồng
  const [idempotencyKey] = useState(() => crypto.randomUUID())
  const [initialValues] = useState<LeaseValues>(() =>
    newLeaseValues(
      room,
      activeFees.map((fee) => fee.id),
      vietnamDateOf(new Date()),
    ),
  )
  const [values, setValues] = useState(initialValues)
  const [tenantId, setTenantId] = useState<number | null>(null)
  const [depositFund, setDepositFund] = useState(activeFunds[0])
  // null: nhận đủ tiền cọc, kể cả khi sửa tiền cọc sau đó
  const [typedDepositReceived, setTypedDepositReceived] = useState<string | null>(null)
  const [depositOccurredAt, setDepositOccurredAt] = useState('')
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors<
    LeaseField | 'tenant' | 'depositReceived' | 'depositOccurredAt'
  >(['tenant', ...leaseFieldOrder, 'depositReceived', 'depositOccurredAt'])
  const tenant = tenants.find((candidate) => candidate.id === tenantId)
  const isWaterMetered = property.waterPricing === 'PER_CUBIC_METER'
  const depositAmount = Number(values.depositAmount)
  const depositReceivedText = typedDepositReceived ?? values.depositAmount
  const depositReceived = depositAmount > 0 ? Number(depositReceivedText) : 0
  const roomPath = rentalPaths.room(property.id, room.id)
  const note = `Phòng ${room.code} · ${property.name}`

  const save = useMutation({
    mutationFn: (lease: NewLease) =>
      sendUntilKnown(
        () => rentalApi.createLease(property.id, room.id, lease),
        () => undefined,
      ),
    onSuccess: async () => {
      // Chuyển trang trước: làm mới trước thì form này vẽ lại với phòng đã có người thuê
      await navigate(roomPath, {
        state: { notice: `Đã tạo hợp đồng phòng ${room.code}.` } satisfies NoticeState,
      })
      await refresh()
    },
    onError: (error) => {
      showFieldErrors(serverFieldErrors(error, leaseFieldByCode) ?? {})
    },
  })

  if (searchParams.get(stepParam) === newTenantStep) {
    return (
      <TenantForm
        title="Thêm khách thuê"
        heading="Khách chính"
        note={note}
        back={{ to: '.', label: 'Tạo hợp đồng' }}
        coOccupantOfLeaseId={null}
        onSaved={async (newTenantId) => {
          setTenantId(newTenantId)
          await navigate('.', { replace: true })
        }}
      />
    )
  }

  const header = (
    <PropertyPageHeader
      title="Tạo hợp đồng"
      note={note}
      back={{ to: roomPath, label: `Phòng ${room.code}` }}
    />
  )
  if (room.status !== 'VACANT') {
    return (
      <>
        {header}
        <p>
          Phòng không còn trống nên không tạo hợp đồng được.{' '}
          <Link className="room-link" to={roomPath}>
            Xem phòng
          </Link>
        </p>
      </>
    )
  }

  const unclearMessage = unclearResultMessageOf(save.error, 'hợp đồng')

  function depositReceivedErrors(): { depositReceived?: string; depositOccurredAt?: string } {
    if (depositAmount === 0) {
      return {}
    }
    if (depositReceivedText === '') {
      return { depositReceived: 'Nhập số tiền, chưa nhận thì nhập 0' }
    }
    if (depositReceived > depositAmount) {
      return { depositReceived: `Không quá tiền cọc ${formatMoney(depositAmount)}` }
    }
    const occurredAtError =
      depositReceived > 0
        ? occurredAtErrorOf(depositOccurredAt, [depositFund], new Date())
        : undefined
    return occurredAtError === undefined ? {} : { depositOccurredAt: occurredAtError }
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = {
      ...leaseErrors(values, isWaterMetered),
      ...(tenant === undefined && { tenant: 'Chọn khách chính' }),
      ...depositReceivedErrors(),
    }
    showFieldErrors(errors)
    if (hasErrors(errors) || tenant === undefined) {
      return
    }
    save.mutate({
      ...toLeaseInput(values, isWaterMetered),
      idempotencyKey,
      mainTenantId: tenant.id,
      depositReceived,
      depositFundId: depositReceived > 0 ? (depositFund?.id ?? null) : null,
      depositOccurredAt: depositReceived > 0 ? occurredAtToApi(depositOccurredAt) : null,
    })
  }

  return (
    <>
      {header}
      <div className="lease-layout">
        <UnsavedChangesPrompt
          hasChanges={
            values !== initialValues ||
            tenantId !== null ||
            typedDepositReceived !== null ||
            depositOccurredAt !== ''
          }
        />
        <form
          id={formId}
          className="rental-panel rental-form-stack"
          noValidate
          onSubmit={handleSubmit}
        >
          <MainTenantField
            tenants={tenants}
            tenant={tenant}
            error={fieldErrors.tenant}
            inputRef={inputRef('tenant')}
            onPick={setTenantId}
            onAddNew={() => {
              setSearchParams({ [stepParam]: newTenantStep })
            }}
          />
          <LeaseFields
            values={values}
            errors={fieldErrors}
            inputRef={inputRef}
            onChange={setValues}
            serviceFees={activeFees}
            isWaterMetered={isWaterMetered}
            maxOccupants={room.maxOccupants}
          />
          {depositAmount > 0 && (
            <RequiredField
              id="lease-deposit-received"
              label="Nhận cọc lúc này"
              hint="Chưa nhận đủ thì ghi số đã nhận, phần còn lại nhận sau ở trang phòng"
              error={fieldErrors.depositReceived}
            >
              {(describedBy) => (
                <MoneyInput
                  id="lease-deposit-received"
                  value={depositReceivedText}
                  inputRef={inputRef('depositReceived')}
                  describedBy={describedBy}
                  isRequired
                  isInvalid={fieldErrors.depositReceived !== undefined}
                  onChange={setTypedDepositReceived}
                />
              )}
            </RequiredField>
          )}
          {depositReceived > 0 && depositFund !== undefined && (
            <>
              <FundField
                label="Nhận cọc bằng"
                funds={activeFunds}
                fund={depositFund}
                onChange={setDepositFund}
              />
              <OccurredAtField
                id="lease-deposit-occurred-at"
                value={depositOccurredAt}
                error={fieldErrors.depositOccurredAt}
                inputRef={inputRef('depositOccurredAt')}
                onChange={setDepositOccurredAt}
              />
            </>
          )}
        </form>
        <div className="lease-summary">
          <LeaseSummary
            values={values}
            depositReceived={depositReceived}
            depositFund={depositFund}
          />
          <p className="form-error" role="alert">
            {unclearMessage}
          </p>
          <div className="sticky-action">
            <SubmitArea
              label={
                depositReceived > 0
                  ? `Tạo hợp đồng, nhận cọc ${formatMoney(depositReceived)}`
                  : 'Tạo hợp đồng'
              }
              formId={formId}
              isPending={save.isPending}
              error={
                unclearMessage !== null ? null : errorOutsideFields(save.error, leaseFieldByCode)
              }
              isReadOnly={!canWrite}
            />
          </div>
        </div>
      </div>
    </>
  )
}
