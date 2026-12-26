import { useMutation, useQuery } from '@tanstack/react-query'
import { useRef, useState, type ReactNode, type SubmitEvent } from 'react'
import { flushSync } from 'react-dom'
import { useNavigate, useParams } from 'react-router'
import { sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { useUnsavedChangesGuard } from '../../../shared/form/useUnsavedChangesGuard'
import { formatMoney } from '../../../shared/format/money'
import { matchesSearch } from '../../../shared/format/search'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { unclearResultMessageOf } from '../leasing/unclearResult'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type MeterSheet, type MeterSheetRow } from '../rentalApi'
import { RentalSearch } from '../RentalSearch'
import { SubmitArea } from '../RentalFormParts'
import { waterPriceUnits } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useRefreshRental } from '../useRental'
import { formatPeriod, periodOrCurrent, shortMonth } from './billingPeriod'
import { BillPreviewSheet } from './BillPreviewSheet'
import './billing.css'
import { goToNextInputOnEnter } from './goToNextInputOnEnter'
import { MeterCard } from './MeterCard'
import type { MeterRowProps } from './MeterFields'
import { MeterTable } from './MeterTable'
import {
  initialValuesOf,
  problemOf,
  rowStateOf,
  toReadingInput,
  type MeterName,
  type RowValues,
} from './meterSheet'
import { MonthPicker } from './MonthPicker'

const formId = 'meter-sheet'

/** PM08: chốt chỉ số cả khu rồi tạo hoá đơn cho các phòng đã đủ số (PF03, PF04, PF20). */
export function MeterSheetPage() {
  const { property } = usePropertyScope()
  const period = periodOrCurrent(useParams().period)
  const query = useQuery({
    queryKey: rentalQueryKeys.meterSheet(property.id, period),
    queryFn: ({ signal }) => rentalApi.getMeterSheet(property.id, period, signal),
  })

  return (
    <div className="rental-page">
      {query.data === undefined && <MeterSheetHeader period={period} />}
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {/* Đổi tháng là bảng khác, số đang gõ không mang sang */}
        {(sheet) => <MeterSheetForm key={sheet.period} sheet={sheet} />}
      </ScreenStateView>
    </div>
  )
}

interface MeterSheetHeaderProps {
  period: string
  summary?: string
  wideSummary?: string
  submit?: ReactNode
}

function MeterSheetHeader({ period, summary, wideSummary, submit }: MeterSheetHeaderProps) {
  const { property } = usePropertyScope()
  const navigate = useNavigate()
  const isDesktop = useIsDesktop()

  return (
    <PropertyPageHeader
      title={
        isDesktop
          ? `Chốt chỉ số tháng ${formatPeriod(period)}`
          : `Chốt chỉ số ${shortMonth(period)}`
      }
      // Máy tính có mục riêng ở menu ngang
      back={
        isDesktop ? undefined : { to: rentalPaths.bills(property.id, period), label: 'Hoá đơn' }
      }
      summary={summary}
      wideSummary={wideSummary}
      actions={
        <>
          <MonthPicker
            period={period}
            onChange={(chosen) => {
              void navigate(rentalPaths.meterSheet(property.id, chosen))
            }}
          />
          {submit}
        </>
      }
    />
  )
}

function MeterSheetForm({ sheet }: { sheet: MeterSheet }) {
  const { property, canWrite } = usePropertyScope()
  const isDesktop = useIsDesktop()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const formRef = useRef<HTMLFormElement>(null)
  const [typedValues, setTypedValues] = useState<ReadonlyMap<number, RowValues>>(new Map())
  const [typing, setTyping] = useState<{ leaseId: number; meter: MeterName } | null>(null)
  const [isSubmitted, setIsSubmitted] = useState(false)
  const [formError, setFormError] = useState('')
  const [search, setSearch] = useState('')
  const { prompt, allowLeaving } = useUnsavedChangesGuard(typedValues.size > 0)

  // Phòng đã có hoá đơn (có thể do máy khác vừa tạo) thì hiện số máy chủ, không hiện số đang gõ
  const valuesOf = (row: MeterSheetRow) =>
    (row.isLocked ? undefined : typedValues.get(row.leaseId)) ?? initialValuesOf(row)

  const save = useMutation({
    mutationFn: (rows: readonly MeterSheetRow[]) =>
      sendUntilKnown(
        () =>
          rentalApi.createBills(
            property.id,
            sheet.period,
            rows.map((row) => toReadingInput(sheet, row, valuesOf(row))),
          ),
        () => undefined,
      ),
    onSuccess: async (bills) => {
      allowLeaving()
      await refresh()
      await navigate(rentalPaths.bills(property.id, sheet.period), {
        state: {
          notice: `Đã tạo ${String(bills.length)} hoá đơn tháng ${formatPeriod(sheet.period)}.`,
        } satisfies NoticeState,
      })
    },
    // Máy khác vừa làm hoá đơn thì tải lại bảng để thấy phòng nào đã khoá
    onError: () => refresh(),
  })

  const preview = useMutation({
    mutationFn: (rows: readonly MeterSheetRow[]) =>
      rentalApi.previewBills(
        property.id,
        sheet.period,
        rows.map((row) => toReadingInput(sheet, row, valuesOf(row))),
      ),
  })

  const rows: readonly MeterRowProps[] = sheet.rows.map((row) => {
    const values = valuesOf(row)
    const state = rowStateOf(sheet, row, values)
    const problem = (meter: MeterName) =>
      problemOf(state, meter, {
        isTyping: typing?.leaseId === row.leaseId && typing.meter === meter,
        isSubmitted,
      })
    return {
      sheet,
      row,
      values,
      state,
      isReadOnly: row.isLocked || !canWrite,
      isTyping: typing?.leaseId === row.leaseId,
      problems: { electricity: problem('electricity'), water: problem('water') },
      onChange: (meter, meterValues) => {
        setTypedValues((current) =>
          new Map(current).set(row.leaseId, { ...values, [meter]: meterValues }),
        )
        setFormError('')
      },
      onTyping: (meter) => {
        setTyping(meter === null ? null : { leaseId: row.leaseId, meter })
      },
    }
  })
  // Tìm chỉ ẩn bớt dòng trên màn; đếm, kiểm tra và lưu vẫn tính mọi phòng
  const shownRows = rows.filter(({ row }) =>
    matchesSearch(search, row.roomCode, row.mainTenantName),
  )
  const readyRows = rows.filter(({ state }) => state.status === 'READY')
  const doneCount = readyRows.length + rows.filter(({ state }) => state.status === 'BILLED').length

  /** Gọi `send` với các phòng đủ số; còn phòng sai thì đưa tới ô sai đầu tiên. */
  function withReadyRows(send: (rows: readonly MeterSheetRow[]) => void) {
    const hasWrongRow = rows.some(isWrong)
    flushSync(() => {
      setIsSubmitted(true)
      // Phòng sai đang bị ẩn thì bỏ tìm để thấy và sửa được
      if (hasWrongRow && !shownRows.some(isWrong)) {
        setSearch('')
      }
      setFormError(
        !hasWrongRow && readyRows.length === 0 ? 'Chưa có phòng nào đủ số để tạo hoá đơn.' : '',
      )
    })
    if (hasWrongRow) {
      formRef.current?.querySelector<HTMLInputElement>('.meter-input[aria-invalid=true]')?.focus()
    } else if (readyRows.length > 0) {
      send(readyRows.map(({ row }) => row))
    }
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    withReadyRows(save.mutate)
  }

  const isDone = rows.every(({ state }) => state.status === 'BILLED')
  const previewButton = (
    <button
      type="button"
      className="button"
      disabled={!canWrite || isDone || preview.isPending || save.isPending}
      onClick={() => {
        withReadyRows(preview.mutate)
      }}
    >
      {preview.isPending ? 'Đang tính...' : 'Xem trước'}
    </button>
  )
  const unclearMessage = unclearResultMessageOf(save.error, 'hoá đơn')
  const submitArea = (
    <SubmitArea
      label="Lưu và tạo hoá đơn"
      formId={formId}
      isPending={save.isPending}
      error={unclearMessage === null ? (save.error ?? preview.error) : null}
      isReadOnly={!canWrite || isDone}
    />
  )
  const errorText = unclearMessage ?? formError

  return (
    <>
      <MeterSheetHeader
        period={sheet.period}
        summary={`${isDesktop ? 'Đã' : 'đã'} nhập ${String(doneCount)}/${String(rows.length)}`}
        wideSummary={` phòng · giá điện ${formatMoney(sheet.electricityPrice)}/kWh · nước ${formatMoney(sheet.waterPrice)}${waterPriceUnits[sheet.waterPricing].slice(1)}`}
        submit={
          isDesktop && (
            <>
              {previewButton}
              {submitArea}
            </>
          )
        }
      />
      {prompt}
      {preview.data && (
        <BillPreviewSheet
          period={sheet.period}
          previews={preview.data}
          onCreate={() => {
            withReadyRows(save.mutate)
          }}
          onClose={preview.reset}
        />
      )}
      {rows.length === 0 ? (
        <p>Tháng này chưa có phòng nào đang thuê.</p>
      ) : (
        <>
          {/* Ngoài form: Enter ở ô tìm không được lưu hoá đơn */}
          <RentalSearch
            label="Tìm phòng, tên khách"
            className="list-search"
            value={search}
            onChange={setSearch}
          />
          <form
            ref={formRef}
            id={formId}
            className="rental-page"
            noValidate
            onSubmit={handleSubmit}
            onKeyDown={goToNextInputOnEnter}
          >
            <div className="meter-progress narrow-only" aria-hidden="true">
              <div style={{ width: `${String((doneCount * 100) / rows.length)}%` }} />
            </div>
            <p className="form-error" role="alert">
              {errorText}
            </p>
            <MeterRows rows={shownRows} />
            <p className="note">
              {isDesktop ? 'Tab hoặc Enter nhảy' : 'Phím Tiếp trên bàn phím nhảy'} sang ô kế tiếp.
              Phòng chưa nhập thì bỏ qua, chỉ tạo hoá đơn cho phòng đã đủ số.
              {search !== '' && ' Lưu sẽ tính cả những phòng đủ số đang ẩn vì tìm kiếm.'}
            </p>
            {!isDesktop && (
              <div className="sticky-action meter-submit">
                {previewButton}
                {submitArea}
              </div>
            )}
          </form>
        </>
      )}
    </>
  )
}

function MeterRows({ rows }: { rows: readonly MeterRowProps[] }) {
  const isDesktop = useIsDesktop()
  if (rows.length === 0) {
    return <p>Không có phòng nào khớp.</p>
  }
  return isDesktop ? (
    <MeterTable rows={rows} />
  ) : (
    <ul className="rental-cards">
      {rows.map((row) => (
        <MeterCard key={row.row.leaseId} {...row} />
      ))}
    </ul>
  )
}

function isWrong({ state }: MeterRowProps): boolean {
  return state.status === 'WRONG'
}
