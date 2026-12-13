import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import { selectAllOnFocus } from '../../../shared/form/selectAllOnFocus'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { UnsavedChangesPrompt } from '../../../shared/form/UnsavedChangesPrompt'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import type { Room, RoomInput, RoomStatus } from '../rentalApi'
import { errorOutsideFields, hasErrors, missingFieldErrors, serverFieldErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { choicesOf, roomStatusLabels } from '../rentalLabels'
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
const maxFloorOrWingLength = 30

// "Đang thuê" tự đổi theo hợp đồng, không chọn tay
const editableStatusLabels: Readonly<Record<Exclude<RoomStatus, 'OCCUPIED'>, string>> = {
  VACANT: roomStatusLabels.VACANT,
  UNDER_REPAIR: roomStatusLabels.UNDER_REPAIR,
}

interface RoomFormProps {
  /** Bỏ trống khi thêm phòng mới. */
  room?: Room
  savedNotice: string
  /** Trang để về khi lưu xong hoặc bỏ dở. */
  returnTo: string
  save: (room: RoomInput) => Promise<void>
}

/** Form phòng của PM05, dùng cho thêm và sửa (PF01). */
export function RoomForm({ room, savedNotice, returnTo, save }: RoomFormProps) {
  const { canWrite } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const [hasChanges, setHasChanges] = useState(false)
  const [values, setValues] = useState<Record<RoomField, string>>({
    code: room?.code ?? '',
    rent: room ? String(room.rent) : '',
    maxOccupants: room ? String(room.maxOccupants) : '',
  })
  const [floorOrWing, setFloorOrWing] = useState(room?.floorOrWing ?? '')
  const [isUnderRepair, setIsUnderRepair] = useState(room?.status === 'UNDER_REPAIR')
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)

  const submit = useMutation({
    mutationFn: save,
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
    if (hasErrors(errors)) {
      return
    }
    submit.mutate({
      code: values.code,
      floorOrWing,
      rent: Number(values.rent),
      maxOccupants: Number(values.maxOccupants),
      isUnderRepair,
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
        id="room-rent"
        label="Giá thuê niêm yết"
        hint="Hợp đồng có thể ghi giá khác."
        error={fieldErrors.rent}
      >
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
      {room?.status === 'OCCUPIED' ? (
        <p className="note">Trạng thái: Đang thuê (tự đổi theo hợp đồng).</p>
      ) : (
        <div className="field">
          <span id="room-status-label" className="field-label">
            Trạng thái
          </span>
          <div className="rental-segments" role="group" aria-labelledby="room-status-label">
            {choicesOf(editableStatusLabels).map((choice) => (
              <button
                key={choice.value}
                type="button"
                aria-pressed={isUnderRepair === (choice.value === 'UNDER_REPAIR')}
                onClick={() => {
                  setIsUnderRepair(choice.value === 'UNDER_REPAIR')
                }}
              >
                {choice.label}
              </button>
            ))}
          </div>
          <p className="note">“Đang thuê” tự bật khi tạo hợp đồng.</p>
        </div>
      )}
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
