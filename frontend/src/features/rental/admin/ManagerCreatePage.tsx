import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import {
  emptyNewPassword,
  validateNewPassword,
  type NewPasswordValues,
} from '../../auth/newPassword'
import { NewPasswordFields } from '../../auth/NewPasswordFields'
import { newAccountFieldErrors, type NewAccountField } from '../../settings/users/newAccountErrors'
import { UsernameField } from '../../settings/users/UsernameField'
import { UserNameFields, type NameValues } from '../../settings/users/UserNameFields'
import { rentalApi, type PropertySummary } from '../rentalApi'
import { hasErrors } from '../rentalForm'
import { PropertySelect, SubmitArea } from '../RentalFormParts'
import { RentalPageHeader } from '../RentalPageHeader'
import { rentalPaths } from '../rentalPaths'
import { useProperties, useRefreshRental } from '../useRental'

type ManagerField = 'propertyId' | NewAccountField

const fieldOrder: readonly ManagerField[] = [
  'propertyId',
  'lastName',
  'firstName',
  'username',
  'newPassword',
  'confirmPassword',
]

const passwordLabel = 'Mật khẩu'

/** PM14: tạo tài khoản quản lý khu và giao khu luôn (PF13). */
export function ManagerCreatePage() {
  const query = useProperties()

  return (
    <>
      <RentalPageHeader
        title="Thêm quản lý nhà trọ"
        back={{ to: rentalPaths.managers, label: 'Quản lý nhà trọ' }}
      />
      <ScreenStateView
        state={queryScreenState(query, (properties) => properties.length === 0)}
        emptyMessage="Chưa có nhà trọ nào. Thêm nhà trọ trước rồi tạo quản lý nhà trọ."
        emptyAction={
          <Link className="button" to={rentalPaths.newProperty}>
            Thêm nhà trọ
          </Link>
        }
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(properties) => (
          <div className="rental-panel rental-form">
            <ManagerCreateForm properties={properties} />
          </div>
        )}
      </ScreenStateView>
    </>
  )
}

/** Dùng ở trang thêm (điện thoại) và cạnh bảng quản lý khu (máy tính). */
export function ManagerCreateForm({ properties }: { properties: readonly PropertySummary[] }) {
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const [propertyId, setPropertyId] = useState('')
  const [names, setNames] = useState<NameValues>({ lastName: '', firstName: '' })
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState<NewPasswordValues>(emptyNewPassword)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)

  const create = useMutation({
    mutationFn: () =>
      rentalApi.createManager({
        propertyId: Number(propertyId),
        username,
        lastName: emptyToNull(names.lastName),
        firstName: names.firstName,
        password: password.newPassword,
      }),
    onSuccess: async (userId) => {
      await refresh()
      await navigate(rentalPaths.manager(userId), {
        state: { notice: 'Đã thêm quản lý nhà trọ.' } satisfies NoticeState,
      })
    },
    onError: (error) => {
      showFieldErrors(newAccountFieldErrors(error) ?? {})
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors: FieldErrors<ManagerField> = {
      ...(propertyId === '' ? { propertyId: 'Chọn nhà trọ' } : {}),
      ...(names.firstName.trim() === '' ? { firstName: 'Nhập tên' } : {}),
      ...(username.trim() === '' ? { username: 'Nhập tên đăng nhập' } : {}),
      ...validateNewPassword(password, passwordLabel),
    }
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      create.mutate()
    }
  }

  return (
    <form className="form" noValidate onSubmit={handleSubmit}>
      <PropertySelect
        id="new-manager-property"
        label="Nhà trọ được giao"
        properties={properties}
        value={propertyId}
        error={fieldErrors.propertyId}
        inputRef={inputRef('propertyId')}
        onChange={setPropertyId}
      />
      <UserNameFields
        idPrefix="new-manager"
        values={names}
        errors={fieldErrors}
        onChange={setNames}
        inputRef={inputRef}
      />
      <UsernameField
        id="new-manager-username"
        value={username}
        error={fieldErrors.username}
        inputRef={inputRef('username')}
        onChange={setUsername}
      />
      <NewPasswordFields
        idPrefix="new-manager"
        label={passwordLabel}
        values={password}
        errors={fieldErrors}
        onChange={setPassword}
        inputRef={inputRef}
      />
      <SubmitArea
        label="Tạo tài khoản"
        isPending={create.isPending}
        error={newAccountFieldErrors(create.error) === undefined ? create.error : null}
      />
    </form>
  )
}
