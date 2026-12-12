import { useMutation, useQuery } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { rentalApi, type AssignableOwner, type PropertySummary } from '../rentalApi'
import { hasErrors, missingFieldErrors } from '../rentalForm'
import { PropertySelect, SubmitArea } from '../RentalFormParts'
import { RentalPageHeader } from '../RentalPageHeader'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useProperties, useRefreshRental } from '../useRental'

type AssignField = 'ownerId' | 'propertyId'

const fieldOrder: readonly AssignField[] = ['ownerId', 'propertyId']

/** PM14: giao một khu cho chủ tiệm rửa xe (PF13); người này vào cả hai phần bằng một tài khoản. */
export function AssignOwnerPage() {
  const properties = useProperties()
  const owners = useQuery({
    queryKey: rentalQueryKeys.assignableOwners,
    queryFn: ({ signal }) => rentalApi.listAssignableOwners(signal),
  })

  return (
    <>
      <RentalPageHeader
        title="Giao nhà trọ cho chủ tiệm"
        back={{ to: rentalPaths.managers, label: 'Quản lý nhà trọ' }}
      />
      <ScreenStateView
        state={combineScreenStates(
          queryScreenState(owners, (choices) => choices.length === 0),
          queryScreenState(properties),
          (ownerChoices, propertyChoices) => ({ ownerChoices, propertyChoices }),
        )}
        emptyMessage="Không còn chủ tiệm nào chưa được giao nhà trọ."
        onRetry={() => {
          void owners.refetch()
          void properties.refetch()
        }}
      >
        {({ ownerChoices, propertyChoices }) => (
          <AssignOwnerForm owners={ownerChoices} properties={propertyChoices} />
        )}
      </ScreenStateView>
    </>
  )
}

interface AssignOwnerFormProps {
  owners: readonly AssignableOwner[]
  properties: readonly PropertySummary[]
}

function AssignOwnerForm({ owners, properties }: AssignOwnerFormProps) {
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const [values, setValues] = useState<Record<AssignField, string>>({ ownerId: '', propertyId: '' })
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)

  const assign = useMutation({
    mutationFn: () => rentalApi.assignOwner(Number(values.ownerId), Number(values.propertyId)),
    onSuccess: async () => {
      // Về danh sách trước rồi mới tải lại: người vừa giao rời khỏi ô chọn của trang này
      await navigate(rentalPaths.managers, {
        state: { notice: 'Đã giao nhà trọ cho chủ tiệm.' } satisfies NoticeState,
      })
      await refresh()
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = missingFieldErrors(values, {
      ownerId: 'Chọn chủ tiệm',
      propertyId: 'Chọn nhà trọ',
    })
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      assign.mutate()
    }
  }

  return (
    <form className="form rental-panel rental-form" noValidate onSubmit={handleSubmit}>
      <RequiredField id="assign-owner" label="Chủ tiệm" error={fieldErrors.ownerId}>
        {(describedBy) => (
          <select
            ref={inputRef('ownerId')}
            id="assign-owner"
            className="text-input"
            value={values.ownerId}
            aria-describedby={describedBy}
            aria-required="true"
            aria-invalid={fieldErrors.ownerId !== undefined}
            onChange={(event) => {
              setValues({ ...values, ownerId: event.target.value })
            }}
          >
            <option value="">Chọn chủ tiệm</option>
            {owners.map((owner) => (
              <option key={owner.userId} value={String(owner.userId)}>
                {owner.fullName} ({owner.username})
              </option>
            ))}
          </select>
        )}
      </RequiredField>
      <PropertySelect
        id="assign-property"
        label="Nhà trọ"
        properties={properties}
        value={values.propertyId}
        error={fieldErrors.propertyId}
        inputRef={inputRef('propertyId')}
        onChange={(propertyId) => {
          setValues({ ...values, propertyId })
        }}
      />
      <SubmitArea
        label="Giao nhà trọ"
        isPending={assign.isPending}
        error={assign.error}
        cancelTo={rentalPaths.managers}
      />
    </form>
  )
}
