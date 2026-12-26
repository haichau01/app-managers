import { keepPreviousData, skipToken, useMutation, useQuery } from '@tanstack/react-query'
import { useId, useMemo, useRef, useState, type SubmitEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { ConfirmPanel } from '../../../shared/ConfirmPanel'
import { RequiredField } from '../../../shared/form/RequiredField'
import { UnsavedChangesPrompt } from '../../../shared/form/UnsavedChangesPrompt'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import {
  adjustmentErrors,
  adjustmentFieldsOf,
  savedRowsOf,
  toAdjustmentInputs,
  type AdjustmentField,
  type AdjustmentRow,
} from '../billing/adjustmentForm'
import { AdjustmentList } from '../billing/AdjustmentList'
import { formatPeriod } from '../billing/billingPeriod'
import { goToNextInputOnEnter } from '../billing/goToNextInputOnEnter'
import { initialValuesOf, rowStateOf, toReadingInput, type RowValues } from '../billing/meterSheet'
import { FundField } from '../FundField'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import {
  rentalApi,
  type Fund,
  type Lease,
  type MeterSheetRow,
  type MoveOutInput,
  type MoveOutPreview,
  type RoomDetail,
} from '../rentalApi'
import { bareRoomCode, roomName } from '../rentalLabels'
import { hasErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useFunds, useRefreshRental, useRoom } from '../useRental'
import './leasing.css'
import { hasBillAfter, moveOutDateError, unbilledPeriods } from './moveOut'
import { MoveOutReadings } from './MoveOutReadings'
import { MoveOutSummary } from './MoveOutSummary'
import { unclearResultMessageOf } from './unclearResult'

/** PM11: trả phòng, làm hoá đơn cuối, trừ cọc và trả lại khách (PF10, PF11). */
export function MoveOutPage() {
  const { property } = usePropertyScope()
  const { roomId = '' } = useParams()
  const roomQuery = useRoom(property.id, roomId)
  const fundsQuery = useFunds(property.id)
  const room = roomQuery.data
  const lease = room?.currentLease

  return (
    <div className="rental-page">
      <PropertyPageHeader
        title={room ? `Trả phòng ${bareRoomCode(room.code)}` : 'Trả phòng'}
        note={lease && `${lease.mainTenant.fullName} · cọc ${formatMoney(lease.depositHeld)}`}
        back={{ to: '..', label: room ? roomName(room.code) : 'Phòng' }}
      />
      <ScreenStateView
        state={combineScreenStates(
          queryScreenState(roomQuery),
          queryScreenState(fundsQuery),
          (loadedRoom, funds) => ({ room: loadedRoom, funds }),
        )}
        emptyMessage=""
        onRetry={() => {
          void roomQuery.refetch()
          void fundsQuery.refetch()
        }}
      >
        {(data) =>
          data.room.currentLease === null ? (
            <p>
              Phòng này không có hợp đồng nào đang hiệu lực.{' '}
              <Link className="room-link" to={rentalPaths.room(property.id, data.room.id)}>
                Xem phòng
              </Link>
            </p>
          ) : (
            <MoveOutForm
              room={data.room}
              lease={data.room.currentLease}
              funds={data.funds.filter((fund) => fund.isActive)}
            />
          )
        }
      </ScreenStateView>
    </div>
  )
}

interface MoveOutFormProps {
  room: RoomDetail
  lease: Lease
  /** Các quỹ đang dùng của khu. */
  funds: readonly Fund[]
}

function MoveOutForm({ room, lease, funds }: MoveOutFormProps) {
  const { property, canWrite } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const isOnline = useOnlineStatus()
  const formId = useId()
  const formRef = useRef<HTMLFormElement>(null)
  // Mỗi lần mở trang một mã: bấm hay gửi lại nhiều lần chỉ trả phòng một lần
  const [idempotencyKey] = useState(() => crypto.randomUUID())
  const today = vietnamDateOf(new Date())
  const [moveOutDate, setMoveOutDate] = useState(today)
  const [typedValues, setTypedValues] = useState<RowValues | null>(null)
  const [typedAdjustments, setTypedAdjustments] = useState<readonly AdjustmentRow[] | null>(null)
  const [fund, setFund] = useState(funds[0])
  const [isSubmitted, setIsSubmitted] = useState(false)
  const [isConfirming, setIsConfirming] = useState(false)
  const dateError = moveOutDateError(moveOutDate, lease.startDate, today)
  // Ngày đang sai thì vẫn giữ các ô chỉ số của tháng này, không để màn trống
  const period = (dateError === null ? moveOutDate : today).slice(0, 7)
  const sheetQuery = useQuery({
    queryKey: rentalQueryKeys.meterSheet(property.id, period),
    queryFn: ({ signal }) => rentalApi.getMeterSheet(property.id, period, signal),
  })
  const sheet = sheetQuery.data
  const row = sheet?.rows.find((candidate) => candidate.leaseId === lease.id)
  const finalRow = row && {
    ...row,
    current: withoutFinalReadings(row.current),
    billId: null,
    isLocked: false,
  }
  const values = typedValues ?? (finalRow ? initialValuesOf(finalRow) : null)
  const reading =
    sheet && row && finalRow && values
      ? { sheet, row, values, state: rowStateOf(sheet, finalRow, values) }
      : null
  const hasLaterBill = hasBillAfter(lease, period)

  // Hoá đơn cuối thay hoá đơn của tháng: lấy sẵn khoản cộng, trừ của hoá đơn đó để sửa (17.5 quy tắc 17a)
  const monthlyBillId = row?.billId ?? null
  const monthlyBillQuery = useQuery({
    queryKey: rentalQueryKeys.bill(property.id, String(monthlyBillId)),
    queryFn:
      monthlyBillId === null
        ? skipToken
        : ({ signal }) => rentalApi.getBill(property.id, String(monthlyBillId), signal),
  })
  const monthlyBillLines = monthlyBillQuery.data?.lines
  const savedAdjustments = useMemo(() => savedRowsOf(monthlyBillLines ?? []), [monthlyBillLines])
  const isMonthlyBillReady = monthlyBillId === null || monthlyBillLines !== undefined
  const adjustments = typedAdjustments ?? savedAdjustments
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors<
    'moveOutDate' | AdjustmentField
  >(['moveOutDate', ...adjustmentFieldsOf(adjustments)])

  const moveOut = moveOutInputOf()
  const previewQuery = useQuery<MoveOutPreview>({
    queryKey: rentalQueryKeys.moveOutPreview(property.id, lease.id, moveOut),
    queryFn:
      moveOut === null || !canWrite
        ? skipToken
        : ({ signal }) => rentalApi.previewMoveOut(property.id, lease.id, moveOut, signal),
    placeholderData: keepPreviousData,
  })
  const preview = moveOut === null ? undefined : previewQuery.data
  const isCalculating = moveOut !== null && previewQuery.isFetching
  const missingPeriods = dateError === null ? unbilledPeriods(lease, moveOutDate) : []

  const save = useMutation({
    mutationFn: ({ input, settled }: { input: MoveOutInput; settled: MoveOutPreview }) =>
      sendUntilKnown(
        () =>
          rentalApi.moveOut(property.id, lease.id, {
            ...input,
            idempotencyKey,
            refundAmount: settled.refundAmount,
            remainingDebt: settled.remainingDebt,
            refundFundId: settled.refundAmount > 0 ? (fund?.id ?? null) : null,
          }),
        () => undefined,
      ),
    onSuccess: async (bill) => {
      // Chuyển trang trước: làm mới trước thì trang này vẽ lại với phòng đã trả
      await navigate(rentalPaths.room(property.id, room.id), {
        state: {
          notice: `Đã trả phòng ${bareRoomCode(room.code)}. Hoá đơn cuối ${bill.code}.`,
        } satisfies NoticeState,
      })
      await refresh()
    },
    onError: async (error) => {
      setIsConfirming(false)
      // Máy khác vừa thu tiền, đổi giá hoặc tạo hoá đơn: lấy số mới để người dùng xem lại
      if (error instanceof ApiError) {
        await refresh()
      }
    },
  })

  /** null khi chưa đủ ngày và chỉ số. Khoản đang nhập dở chưa tính vào, bấm Trả phòng thì mới nhắc. */
  function moveOutInputOf(): MoveOutInput | null {
    if (
      dateError !== null ||
      hasLaterBill ||
      !isMonthlyBillReady ||
      reading?.state.status !== 'READY'
    ) {
      return null
    }
    const { electricity, water } = toReadingInput(reading.sheet, reading.row, reading.values)
    const complete = adjustments.filter((adjustment) => !hasErrors(adjustmentErrors([adjustment])))
    return { moveOutDate, electricity, water, adjustments: toAdjustmentInputs(complete) }
  }

  /** Kiểm tra và đưa tới ô còn thiếu; null khi chưa trả phòng được. */
  function checkedMoveOut(): { input: MoveOutInput; settled: MoveOutPreview } | null {
    setIsSubmitted(true)
    const errors = {
      ...adjustmentErrors(adjustments),
      ...(dateError !== null && { moveOutDate: dateError }),
    }
    showFieldErrors(errors)
    if (hasErrors(errors)) {
      return null
    }
    if (moveOut === null) {
      formRef.current?.querySelector<HTMLInputElement>('.meter-input[aria-invalid=true]')?.focus()
    } else if (preview === undefined) {
      void previewQuery.refetch()
    } else {
      return { input: moveOut, settled: preview }
    }
    return null
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setIsConfirming(checkedMoveOut() !== null)
  }

  function confirmMoveOut() {
    // Có thể vừa thêm khoản mới sau khi khung hỏi hiện ra
    const checked = checkedMoveOut()
    if (checked === null) {
      setIsConfirming(false)
    } else {
      save.mutate(checked)
    }
  }

  const unclearMessage = unclearResultMessageOf(save.error, 'lần trả phòng')

  return (
    <div className="lease-layout">
      <form
        ref={formRef}
        id={formId}
        className="rental-panel rental-form-stack"
        noValidate
        onSubmit={handleSubmit}
        onKeyDown={goToNextInputOnEnter}
      >
        <UnsavedChangesPrompt hasChanges={typedValues !== null || typedAdjustments !== null} />
        <RequiredField id="move-out-date" label="Ngày trả" error={dateError ?? undefined}>
          {(describedBy) => (
            <input
              ref={inputRef('moveOutDate')}
              id="move-out-date"
              className="text-input move-out-date"
              type="date"
              min={lease.startDate}
              max={today}
              value={moveOutDate}
              aria-describedby={describedBy}
              aria-required="true"
              aria-invalid={dateError !== null}
              onChange={(event) => {
                setMoveOutDate(event.target.value)
              }}
            />
          )}
        </RequiredField>
        {missingPeriods[0] !== undefined && (
          <div className="rental-warning move-out-missing" role="status">
            Chưa có hoá đơn tháng {missingPeriods.map(formatPeriod).join(', ')}. Trả phòng xong thì
            không tạo bù được, tiền phòng và dịch vụ các tháng này sẽ không được tính.
            <Link className="room-link" to={rentalPaths.meterSheet(property.id, missingPeriods[0])}>
              Tạo hoá đơn trước
            </Link>
          </div>
        )}
        {reading ? (
          <MoveOutReadings
            {...reading}
            hasLaterBill={hasLaterBill}
            isSubmitted={isSubmitted}
            onChange={setTypedValues}
          />
        ) : (
          <ScreenStateView
            state={queryScreenState(sheetQuery)}
            emptyMessage=""
            onRetry={() => {
              void sheetQuery.refetch()
            }}
          >
            {() => <p>Không tìm thấy số cũ của phòng này. Mở lại phòng để xem.</p>}
          </ScreenStateView>
        )}
        {isMonthlyBillReady ? (
          <AdjustmentList
            rows={adjustments}
            addLabel="+ Thêm bồi thường, khoản trừ"
            errors={fieldErrors}
            inputRef={inputRef}
            onChange={setTypedAdjustments}
          />
        ) : (
          <ScreenStateView
            state={queryScreenState(monthlyBillQuery)}
            emptyMessage=""
            onRetry={() => {
              void monthlyBillQuery.refetch()
            }}
          >
            {() => null}
          </ScreenStateView>
        )}
        {preview !== undefined && preview.refundAmount > 0 && fund !== undefined && (
          <>
            <FundField
              label="Chi lại bằng"
              accountLabel="Chi từ tài khoản"
              funds={funds}
              fund={fund}
              onChange={setFund}
            />
            {fund.balance < preview.refundAmount && (
              <p className="rental-warning" role="status">
                {fund.name} đang còn {formatMoney(fund.balance)}. Trả khách xong quỹ sẽ âm. Vẫn lưu
                được.
              </p>
            )}
          </>
        )}
      </form>
      <div className="lease-summary">
        <section className="move-out-summary" aria-busy={isCalculating}>
          <h2>Quyết toán</h2>
          {preview !== undefined && <MoveOutSummary preview={preview} period={period} />}
          {preview === undefined && !previewQuery.isError && (
            <p className="note">
              {isCalculating
                ? 'Đang tính...'
                : 'Nhập đúng ngày trả và đủ chỉ số cuối để xem số tiền.'}
            </p>
          )}
          {moveOut !== null && previewQuery.isError && (
            <p className="form-error" role="alert">
              {errorMessageOf(previewQuery.error)}
            </p>
          )}
        </section>
        <p className="form-error" role="alert">
          {unclearMessage}
        </p>
        {isConfirming && preview !== undefined ? (
          <ConfirmPanel
            label="Xác nhận trả phòng"
            question={`${confirmQuestionOf(room.code, preview, fund)} Hợp đồng kết thúc, phòng về Trống.`}
          >
            <div className="confirm-actions">
              <button
                type="button"
                className="button"
                disabled={save.isPending}
                onClick={() => {
                  setIsConfirming(false)
                }}
              >
                Xem lại
              </button>
              <button
                type="button"
                className="button-primary"
                disabled={save.isPending || isCalculating || !isOnline}
                onClick={confirmMoveOut}
              >
                {save.isPending ? 'Đang lưu...' : 'Đồng ý trả phòng'}
              </button>
            </div>
          </ConfirmPanel>
        ) : (
          <div className="sticky-action">
            <SubmitArea
              label={submitLabelOf(preview)}
              formId={formId}
              isPending={save.isPending}
              error={unclearMessage === null ? save.error : null}
              // Đang tính lại thì chưa cho bấm: số trên nút phải đúng với các ô đã nhập
              isReadOnly={!canWrite || isCalculating || hasLaterBill || !isMonthlyBillReady}
            />
          </div>
        )}
      </div>
    </div>
  )
}

/**
 * Chỉ số đã chốt của tháng không phải số cuối: để trống cho người dùng đọc lại đồng hồ. Phần thay đồng hồ giữ lại, bỏ đi thì
 * tính thiếu điện, nước của đồng hồ cũ (17.5 quy tắc 9).
 */
function withoutFinalReadings(current: MeterSheetRow['current']): MeterSheetRow['current'] {
  return (
    current && {
      ...current,
      electricity: { ...current.electricity, reading: '' },
      water: current.water && { ...current.water, reading: '' },
    }
  )
}

function confirmQuestionOf(roomCode: string, preview: MoveOutPreview, fund?: Fund): string {
  if (preview.refundAmount > 0) {
    const debt =
      preview.remainingDebt > 0 ? `, khách còn nợ ${formatMoney(preview.remainingDebt)}` : ''
    return `Trả phòng ${bareRoomCode(roomCode)}, chi lại ${formatMoney(preview.refundAmount)} từ ${fund?.name ?? 'quỹ'}${debt}?`
  }
  return preview.remainingDebt > 0
    ? `Trả phòng ${bareRoomCode(roomCode)}, khách còn nợ ${formatMoney(preview.remainingDebt)}?`
    : `Trả phòng ${bareRoomCode(roomCode)}?`
}

function submitLabelOf(preview: MoveOutPreview | undefined): string {
  if (preview !== undefined && preview.refundAmount > 0) {
    return `Trả phòng, chi lại ${formatMoney(preview.refundAmount)}`
  }
  return preview !== undefined && preview.remainingDebt > 0
    ? `Trả phòng, khách còn nợ ${formatMoney(preview.remainingDebt)}`
    : 'Trả phòng'
}
