import { useMutation, useQuery } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalApi, type Property } from '../rentalApi'
import { errorOutsideFields, hasErrors, missingFieldErrors, serverFieldErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { rentalQueryKeys, useRefreshRental } from '../useRental'
import { PropertyFields } from './PropertyFields'
import {
  propertyFieldByCode,
  propertyFieldOrder,
  propertyValuesOf,
  requiredPropertyMessages,
  toPropertySettings,
} from './propertyForm'
import { usePropertyScope } from './usePropertyScope'

/** PM16, mục Cài đặt khu (PF02). */
export function PropertySettingsPage() {
  const { property } = usePropertyScope()
  const query = useQuery({
    queryKey: rentalQueryKeys.property(property.id),
    queryFn: ({ signal }) => rentalApi.getProperty(property.id, signal),
  })

  return (
    <ScreenStateView
      state={queryScreenState(query)}
      emptyMessage=""
      onRetry={() => {
        void query.refetch()
      }}
    >
      {(settings) => <PropertySettingsForm property={settings} />}
    </ScreenStateView>
  )
}

function PropertySettingsForm({ property }: { property: Property }) {
  const { canWrite } = usePropertyScope()
  const refresh = useRefreshRental()
  const [values, setValues] = useState(() => propertyValuesOf(property))
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(propertyFieldOrder)

  const save = useMutation({
    mutationFn: () => rentalApi.updateProperty(property.id, toPropertySettings(values)),
    onSuccess: refresh,
    onError: (error) => {
      showFieldErrors(serverFieldErrors(error, propertyFieldByCode) ?? {})
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = missingFieldErrors(values, requiredPropertyMessages)
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      save.mutate()
    }
  }

  return (
    <form className="form rental-form" noValidate onSubmit={handleSubmit}>
      <p className="note">Mã khu: {property.code} (không đổi được)</p>
      <PropertyFields
        values={values}
        errors={fieldErrors}
        inputRef={inputRef}
        onChange={(changed) => {
          // Đang sửa tiếp thì câu "Đã lưu" không còn đúng
          save.reset()
          setValues(changed)
        }}
      />
      <p className="note">
        Giá mới chỉ áp dụng cho hoá đơn tạo sau khi lưu; hoá đơn cũ giữ giá cũ.
      </p>
      <p className="form-success" role="status">
        {save.isSuccess && 'Đã lưu cài đặt khu.'}
      </p>
      <SubmitArea
        label="Lưu"
        isPending={save.isPending}
        error={errorOutsideFields(save.error, propertyFieldByCode)}
        isReadOnly={!canWrite}
      />
    </form>
  )
}
