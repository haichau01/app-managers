import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { UnsavedChangesPrompt } from '../../../shared/form/UnsavedChangesPrompt'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { PropertyBillingFields, PropertyInfoFields } from '../properties/PropertyFields'
import {
  emptyPropertyValues,
  propertyFieldByCode,
  propertyFieldOrder,
  requiredPropertyMessages,
  toPropertySettings,
} from '../properties/propertyForm'
import { rentalApi } from '../rentalApi'
import { errorOutsideFields, hasErrors, missingFieldErrors, serverFieldErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { RentalPageHeader } from '../RentalPageHeader'
import { rentalPaths } from '../rentalPaths'
import { useRefreshRental } from '../useRental'

const maxCodeLength = 4

/** PM14: thêm khu trọ (PF01). Mã khu đứng đầu mọi mã hoá đơn, phiếu của khu nên không đổi được về sau. */
export function PropertyCreatePage() {
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const [values, setValues] = useState(emptyPropertyValues)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(propertyFieldOrder)

  const fields = { values, errors: fieldErrors, inputRef, onChange: setValues }

  const create = useMutation({
    mutationFn: () =>
      rentalApi.createProperty({ code: values.code, ...toPropertySettings(values) }),
    onSuccess: async () => {
      await refresh()
      await navigate(rentalPaths.admin, {
        state: { notice: `Đã thêm ${values.name.trim()}.` } satisfies NoticeState,
      })
    },
    onError: (error) => {
      showFieldErrors(serverFieldErrors(error, propertyFieldByCode) ?? {})
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = missingFieldErrors(values, {
      code: 'Nhập mã ngắn',
      ...requiredPropertyMessages,
    })
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      create.mutate()
    }
  }

  return (
    <>
      <RentalPageHeader title="Thêm nhà trọ" back={{ to: rentalPaths.admin, label: 'Nhà trọ' }} />
      <form className="form rental-wide-form" noValidate onSubmit={handleSubmit}>
        <UnsavedChangesPrompt hasChanges={values !== emptyPropertyValues} />
        <PropertyInfoFields
          {...fields}
          codeField={
            <RequiredField
              id="property-code"
              label="Mã ngắn"
              hint="2–4 chữ cái, ví dụ KA. Không đổi được sau khi tạo"
              error={fieldErrors.code}
            >
              {(describedBy) => (
                <input
                  ref={inputRef('code')}
                  id="property-code"
                  className="text-input"
                  type="text"
                  maxLength={maxCodeLength}
                  autoComplete="off"
                  autoCapitalize="characters"
                  spellCheck={false}
                  value={values.code}
                  aria-describedby={describedBy}
                  aria-required="true"
                  aria-invalid={fieldErrors.code !== undefined}
                  onChange={(event) => {
                    setValues({ ...values, code: event.target.value.toUpperCase() })
                  }}
                />
              )}
            </RequiredField>
          }
        />
        <PropertyBillingFields {...fields} />
        <SubmitArea
          label="Thêm nhà trọ"
          isPending={create.isPending}
          cancelTo={rentalPaths.admin}
          error={errorOutsideFields(create.error, propertyFieldByCode)}
        />
      </form>
    </>
  )
}
