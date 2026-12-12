import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { PropertyFields } from '../properties/PropertyFields'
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
import { rentalPaths } from '../rentalPaths'
import { useRefreshRental } from '../useRental'

const maxCodeLength = 4

/** PM14: thêm khu trọ (PF01). Mã khu đứng đầu mọi mã hoá đơn, phiếu của khu nên không đổi được về sau. */
export function PropertyCreatePage() {
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const [values, setValues] = useState(emptyPropertyValues)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(propertyFieldOrder)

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
      code: 'Nhập mã khu',
      ...requiredPropertyMessages,
    })
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      create.mutate()
    }
  }

  return (
    <>
      <BreadcrumbHeading to={rentalPaths.admin} parentLabel="Khu trọ" title="Thêm khu" />
      <form className="form rental-form" noValidate onSubmit={handleSubmit}>
        <RequiredField
          id="property-code"
          label="Mã khu"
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
        <PropertyFields
          values={values}
          errors={fieldErrors}
          inputRef={inputRef}
          onChange={setValues}
        />
        <SubmitArea
          label="Thêm khu"
          isPending={create.isPending}
          error={errorOutsideFields(create.error, propertyFieldByCode)}
        />
      </form>
    </>
  )
}
