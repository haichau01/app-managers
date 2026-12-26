import { useMutation } from '@tanstack/react-query'
import { useState, type ReactNode, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { MoreFields } from '../../../shared/form/MoreFields'
import { RequiredField } from '../../../shared/form/RequiredField'
import { selectAllOnFocus } from '../../../shared/form/selectAllOnFocus'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { UnsavedChangesPrompt } from '../../../shared/form/UnsavedChangesPrompt'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import type { Room, RoomInput, RoomStatus } from '../rentalApi'
import { errorOutsideFields, hasErrors, missingFieldErrors, serverFieldErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { roomStatusLabels } from '../rentalLabels'
import { useRefreshRental } from '../useRental'
import { usePropertyScope } from './usePropertyScope'

type RoomField = 'code' | 'rent' | 'maxOccupants'

const fieldOrder: readonly RoomField[] = ['code', 'rent', 'maxOccupants']

const requiredMessages: Readonly<Record<RoomField, string>> = {
  code: 'Nhập mã phòng',
  rent: 'Nhập giá thuê',
  maxOccupants: 'Nhập số người tối đa',
}

const fieldByCode: Readonly<Record<string, RoomField>> = {
  ROOM_CODE_TAKEN: 'code',
  INVALID_ROOM_CODE: 'code',
  INVALID_RENT: 'rent',
  INVALID_MAX_OCCUPANTS: 'maxOccupants',
}

const maxRoomCodeLength = 20
const usualMaxOccupants = 4
const maxFloorOrWingLength = 30

// Sửa phòng thì "Đang thuê" tự đổi theo việc cho thuê, trả phòng, không chọn tay
const editableStatuses: readonly RoomStatus[] = ['VACANT', 'UNDER_REPAIR']
// Thêm phòng đang có người ở: ghi luôn khách và tiền cọc
const newRoomStatuses: readonly RoomStatus[] = ['VACANT', 'OCCUPIED', 'UNDER_REPAIR']

export type RoomDefaults = Pick<Room, 'code' | 'floorOrWing' | 'rent' | 'maxOccupants'>

interface RoomFormProps {
  /** Bỏ trống khi thêm phòng mới. */
  room?: Room
  /** Điền sẵn khi nhân đôi phòng. */
  defaults?: RoomDefaults
  /**
   * Các ô khách thuê khi thêm phòng đang có người ở, nhận giá thuê đang gõ để gợi ý tiền cọc; bỏ trống thì không chọn được
   * "Đang thuê".
   */
  renderTenancy?: (rent: string) => ReactNode
  /** Kiểm tra các ô khách thuê, tự hiện lỗi. */
  isTenancyValid?: () => boolean
  savedNotice: string
  /** Trang để về khi lưu xong hoặc bỏ dở. */
  returnTo: string
  save: (room: RoomInput, isOccupied: boolean) => Promise<void>
}

/** Form phòng của PM05, dùng cho thêm và sửa (PF01). */
export function RoomForm({
  room,
  defaults = room,
  renderTenancy,
  isTenancyValid = () => true,
  savedNotice,
  returnTo,
  save,
}: RoomFormProps) {
  const { canWrite } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const [hasChanges, setHasChanges] = useState(false)
  const [values, setValues] = useState<Record<RoomField, string>>({
    code: defaults?.code ?? '',
    rent: defaults ? String(defaults.rent) : '',
    maxOccupants: String(defaults?.maxOccupants ?? usualMaxOccupants),
  })
  const [floorOrWing, setFloorOrWing] = useState(defaults?.floorOrWing ?? '')
  const [status, setStatus] = useState<RoomStatus>(room?.status ?? 'VACANT')
  const statuses = renderTenancy === undefined ? editableStatuses : newRoomStatuses
  const isNewlyOccupied = room === undefined && status === 'OCCUPIED'
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)

  const submit = useMutation({
    mutationFn: (input: RoomInput) => save(input, isNewlyOccupied),
    onSuccess: async () => {
      await refresh()
      await navigate(returnTo, {
        state: { notice: savedNotice } satisfies NoticeState,
      })
    },
    onError: (error) => {
      showFieldErrors(serverFieldErrors(error, fieldByCode) ?? {})
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = missingFieldErrors(values, requiredMessages)
    showFieldErrors(errors)
    // Kiểm tra cả hai phần để mọi ô sai cùng hiện một lần
    const isTenancyReady = !isNewlyOccupied || isTenancyValid()
    if (hasErrors(errors) || !isTenancyReady) {
      return
    }
    submit.mutate({
      code: values.code,
      floorOrWing,
      rent: Number(values.rent),
      maxOccupants: Number(values.maxOccupants),
      isUnderRepair: status === 'UNDER_REPAIR',
    })
  }

  return (
    <form
      className="rental-panel rental-form rental-form-columns"
      noValidate
      onSubmit={handleSubmit}
      onChange={() => {
        setHasChanges(true)
      }}
    >
      <UnsavedChangesPrompt hasChanges={hasChanges} />
      <RequiredField
        id="room-code"
        label="Mã phòng"
        hint="Không trùng với phòng khác."
        error={fieldErrors.code}
      >
        {(describedBy) => (
          <input
            ref={inputRef('code')}
            id="room-code"
            className="text-input"
            type="text"
            maxLength={maxRoomCodeLength}
            autoComplete="off"
            value={values.code}
            aria-describedby={describedBy}
            aria-required="true"
            aria-invalid={fieldErrors.code !== undefined}
            onChange={(event) => {
              setValues({ ...values, code: event.target.value })
            }}
          />
        )}
      </RequiredField>
      <RequiredField id="room-rent" label="Giá thuê" error={fieldErrors.rent}>
        {(describedBy) => (
          <span className="input-with-unit">
            <MoneyInput
              id="room-rent"
              value={values.rent}
              inputRef={inputRef('rent')}
              describedBy={describedBy}
              isRequired
              isInvalid={fieldErrors.rent !== undefined}
              onChange={(rent) => {
                setValues({ ...values, rent })
              }}
            />
            <span className="input-unit" aria-hidden="true">
              đ/tháng
            </span>
          </span>
        )}
      </RequiredField>
      {room?.status === 'OCCUPIED' ? (
        <p className="note">Trạng thái: Đang thuê (tự đổi khi trả phòng).</p>
      ) : (
        <div className="field">
          <span id="room-status-label" className="field-label">
            Trạng thái
          </span>
          <div className="rental-segments" role="group" aria-labelledby="room-status-label">
            {statuses.map((choice) => (
              <button
                key={choice}
                type="button"
                aria-pressed={status === choice}
                onClick={() => {
                  setStatus(choice)
                  setHasChanges(true)
                }}
              >
                {roomStatusLabels[choice]}
              </button>
            ))}
          </div>
          <p className="note">
            {renderTenancy === undefined
              ? '“Đang thuê” tự bật khi cho thuê phòng.'
              : 'Phòng có người ở thì chọn “Đang thuê” để ghi tên khách và tiền cọc.'}
          </p>
        </div>
      )}
      {isNewlyOccupied && renderTenancy?.(values.rent)}
      <MoreFields
        label="Tầng, số người tối đa"
        isInitiallyOpen={room !== undefined}
        hasError={fieldErrors.maxOccupants !== undefined}
      >
        <div className="field">
          <label htmlFor="room-floor-or-wing">
            Tầng hoặc dãy <span className="rental-optional">(không bắt buộc)</span>
          </label>
          <input
            id="room-floor-or-wing"
            className="text-input"
            type="text"
            maxLength={maxFloorOrWingLength}
            autoComplete="off"
            value={floorOrWing}
            onChange={(event) => {
              setFloorOrWing(event.target.value)
            }}
          />
        </div>
        <RequiredField
          id="room-max-occupants"
          label="Số người tối đa"
          error={fieldErrors.maxOccupants}
        >
          {(describedBy) => (
            <input
              ref={inputRef('maxOccupants')}
              id="room-max-occupants"
              className="text-input"
              type="text"
              inputMode="numeric"
              maxLength={2}
              autoComplete="off"
              value={values.maxOccupants}
              aria-describedby={describedBy}
              aria-required="true"
              aria-invalid={fieldErrors.maxOccupants !== undefined}
              onFocus={selectAllOnFocus}
              onChange={(event) => {
                setValues({ ...values, maxOccupants: event.target.value.replace(/\D/g, '') })
              }}
            />
          )}
        </RequiredField>
      </MoreFields>
      <SubmitArea
        label="Lưu phòng"
        isPending={submit.isPending}
        error={errorOutsideFields(submit.error, fieldByCode)}
        isReadOnly={!canWrite}
        cancelTo={returnTo}
      />
    </form>
  )
}
