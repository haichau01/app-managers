import { useMutation, useQuery } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate, useParams } from 'react-router'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { UnsavedChangesPrompt } from '../../../shared/form/UnsavedChangesPrompt'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import {
  rentalApi,
  type Lease,
  type Property,
  type RoomDetail,
  type ServiceFee,
} from '../rentalApi'
import { roomName } from '../rentalLabels'
import { errorOutsideFields, hasErrors, serverFieldErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useRefreshRental, useRoom } from '../useRental'
import { DeleteLease } from './DeleteLease'
import { LeaseFields } from './LeaseFields'
import {
  leaseErrors,
  leaseFieldByCode,
  leaseFieldOrder,
  leaseValuesOf,
  toLeaseInput,
} from './leaseForm'
import './leasing.css'

/** Sửa hợp đồng đang hiệu lực (PF09). */
export function LeaseEditPage() {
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
  const room = roomQuery.data

  return (
    <>
      <PropertyPageHeader
        title="Sửa hợp đồng"
        note={room && `${roomName(room.code)} · ${property.name}`}
        back={{ to: '../..', label: room ? roomName(room.code) : 'Phòng' }}
      />
      <ScreenStateView
        state={combineScreenStates(
          queryScreenState(roomQuery),
          combineScreenStates(
            queryScreenState(propertyQuery),
            queryScreenState(feesQuery),
            (settings, fees) => ({ settings, fees }),
          ),
          (loadedRoom, rest) => ({ room: loadedRoom, ...rest }),
        )}
        emptyMessage=""
        onRetry={() => {
          void roomQuery.refetch()
          void propertyQuery.refetch()
          void feesQuery.refetch()
        }}
      >
        {(data) =>
          data.room.currentLease === null ? (
            <p>Phòng này không có hợp đồng nào đang hiệu lực.</p>
          ) : (
            <LeaseEditView {...data} lease={data.room.currentLease} />
          )
        }
      </ScreenStateView>
    </>
  )
}

interface LeaseEditFormProps {
  room: RoomDetail
  lease: Lease
  settings: Property
  fees: readonly ServiceFee[]
}

function LeaseEditView(props: LeaseEditFormProps) {
  const { canWrite } = usePropertyScope()
  return (
    <>
      <LeaseEditForm {...props} />
      {canWrite && <DeleteLease room={props.room} lease={props.lease} />}
    </>
  )
}

function LeaseEditForm({ room, lease, settings, fees }: LeaseEditFormProps) {
  const { property, canWrite } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const [initialValues] = useState(() => leaseValuesOf(lease))
  const [values, setValues] = useState(initialValues)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(leaseFieldOrder)
  const isBilled = lease.bills.length > 0
  // Đã có hoá đơn thì gửi lại đúng số lúc vào đã lưu, dù khu vừa đổi cách tính nước
  const isWaterMetered = isBilled
    ? lease.moveInReading.waterReading !== null
    : settings.waterPricing === 'PER_CUBIC_METER'
  const roomPath = rentalPaths.room(property.id, room.id)

  const save = useMutation({
    mutationFn: () =>
      rentalApi.updateLease(property.id, lease.id, toLeaseInput(values, isWaterMetered)),
    onSuccess: async () => {
      await refresh()
      await navigate(roomPath, {
        state: { notice: 'Đã lưu hợp đồng.' } satisfies NoticeState,
      })
    },
    onError: (error) => {
      showFieldErrors(serverFieldErrors(error, leaseFieldByCode) ?? {})
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = leaseErrors(values, isWaterMetered)
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      save.mutate()
    }
  }

  return (
    <form className="rental-panel rental-form rental-form-stack" noValidate onSubmit={handleSubmit}>
      <UnsavedChangesPrompt hasChanges={values !== initialValues} />
      <div className="field">
        <span className="field-label">Khách chính</span>
        <span className="text-input rental-fixed-value">{lease.mainTenant.fullName}</span>
      </div>
      <LeaseFields
        values={values}
        errors={fieldErrors}
        inputRef={inputRef}
        onChange={setValues}
        // Phí đã ngừng dùng vẫn hiện nếu hợp đồng đang áp dụng
        serviceFees={fees.filter(
          (fee) => fee.isActive || lease.serviceFees.some((current) => current.id === fee.id),
        )}
        isWaterMetered={isWaterMetered}
        maxOccupants={room.maxOccupants}
        isBilled={isBilled}
        isEditing
        hasEndDate={lease.endDate !== null}
      />
      <SubmitArea
        label="Lưu hợp đồng"
        isPending={save.isPending}
        error={errorOutsideFields(save.error, leaseFieldByCode)}
        isReadOnly={!canWrite}
        cancelTo={roomPath}
      />
    </form>
  )
}
