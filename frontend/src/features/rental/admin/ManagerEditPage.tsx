import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { newAccountFieldErrors } from '../../settings/users/newAccountErrors'
import {
  UserNameFields,
  type NameValues,
  type ProfileField,
} from '../../settings/users/UserNameFields'
import { rentalApi, type PropertyManager, type PropertySummary } from '../rentalApi'
import { hasErrors } from '../rentalForm'
import { PropertySelect, SubmitArea } from '../RentalFormParts'
import { rentalPaths } from '../rentalPaths'
import { useProperties, useRefreshRental } from '../useRental'
import { ManagerScreen } from './ManagerScreen'

type EditField = 'propertyId' | ProfileField

const fieldOrder: readonly EditField[] = ['propertyId', 'lastName', 'firstName']

/** PM14: sửa họ tên, đổi khu của quản lý khu; với chủ tiệm chỉ đổi khu (PF13). */
export function ManagerEditPage() {
  const properties = useProperties()

  return (
    <ManagerScreen title="Sửa">
      {(manager) => (
        <ScreenStateView
          state={queryScreenState(properties)}
          emptyMessage=""
          onRetry={() => {
            void properties.refetch()
          }}
        >
          {(choices) => <ManagerEditForm manager={manager} properties={choices} />}
        </ScreenStateView>
      )}
    </ManagerScreen>
  )
}

interface ManagerEditFormProps {
  manager: PropertyManager
  properties: readonly PropertySummary[]
}

function ManagerEditForm({ manager, properties }: ManagerEditFormProps) {
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  // Họ tên chủ tiệm sửa ở M20; ở đây chỉ đổi khu
  const canRename = manager.role === 'PROPERTY_MANAGER'
  const [propertyId, setPropertyId] = useState(String(manager.propertyId ?? ''))
  const [names, setNames] = useState<NameValues>({
    lastName: manager.lastName ?? '',
    firstName: manager.firstName,
  })
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)

  const save = useMutation({
    mutationFn: () =>
      canRename
        ? rentalApi.updateManager(manager.userId, {
            propertyId: Number(propertyId),
            lastName: emptyToNull(names.lastName),
            firstName: names.firstName,
          })
        : rentalApi.assignOwner(manager.userId, Number(propertyId)),
    onSuccess: async () => {
      await refresh()
      await navigate(rentalPaths.manager(manager.userId), {
        state: { notice: 'Đã lưu.' } satisfies NoticeState,
      })
    },
    onError: (error) => {
      showFieldErrors(newAccountFieldErrors(error) ?? {})
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors: FieldErrors<EditField> = {
      ...(propertyId === '' ? { propertyId: 'Chọn nhà trọ' } : {}),
      ...(names.firstName.trim() === '' ? { firstName: 'Nhập tên' } : {}),
    }
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      save.mutate()
    }
  }

  return (
    <form className="form rental-panel rental-form" noValidate onSubmit={handleSubmit}>
      <PropertySelect
        id="edit-manager-property"
        label="Nhà trọ được giao"
        properties={properties}
        value={propertyId}
        error={fieldErrors.propertyId}
        inputRef={inputRef('propertyId')}
        onChange={setPropertyId}
      />
      {canRename && (
        <>
          <p className="note">Đổi nhà trọ thì người này bị đăng xuất và phải đăng nhập lại.</p>
          <UserNameFields
            idPrefix="edit-manager"
            values={names}
            errors={fieldErrors}
            onChange={setNames}
            inputRef={inputRef}
          />
        </>
      )}
      <SubmitArea
        label="Lưu"
        cancelTo={rentalPaths.managers}
        isPending={save.isPending}
        error={newAccountFieldErrors(save.error) === undefined ? save.error : null}
      />
    </form>
  )
}
