import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { BreadcrumbHeading } from '../../shared/BreadcrumbHeading'
import { ApiError } from '../../shared/api/ApiError'
import { errorMessageOf } from '../../shared/api/errorMessages'
import { emptyToNull } from '../../shared/form/emptyToNull'
import { OptionalField } from '../../shared/form/OptionalField'
import { RequiredField } from '../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../shared/form/useFieldErrors'
import { queryScreenState } from '../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../shared/screen-state/ScreenStateView'
import { settingsApi, settingsQueryKeys, type ShopSettings } from './settingsApi'

type ShopField = 'name' | 'address' | 'phone'

const fieldOrder: readonly ShopField[] = ['name', 'address', 'phone']

// Mục 9.3: độ dài tối đa của từng cột; ô nhập dừng ở đó để người dùng không gõ thừa
const maxLength: Readonly<Record<ShopField, number>> = { name: 100, address: 200, phone: 20 }

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (.claude/glossary.md)
const fieldErrorByCode: Readonly<Record<string, { field: ShopField; message: string }>> = {
  INVALID_NAME: { field: 'name', message: 'Nhập tên tiệm, tối đa 100 ký tự' },
  INVALID_ADDRESS: { field: 'address', message: 'Địa chỉ tối đa 200 ký tự' },
  INVALID_PHONE: {
    field: 'phone',
    message: 'Số điện thoại chỉ gồm số, dấu cách và + . -, tối đa 20 ký tự',
  },
}

/** M20, mục Thông tin tiệm (F37). */
export function ShopSettingsPage() {
  const query = useQuery({
    queryKey: settingsQueryKeys.shop,
    queryFn: ({ signal }) => settingsApi.getShop(signal),
  })

  return (
    <>
      <BreadcrumbHeading to=".." parentLabel="Cài đặt" title="Thông tin tiệm" />
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(shop) => <ShopSettingsForm saved={shop} />}
      </ScreenStateView>
    </>
  )
}

function ShopSettingsForm({ saved }: { saved: ShopSettings }) {
  const queryClient = useQueryClient()
  const [values, setValues] = useState<Record<ShopField, string>>({
    name: saved.name,
    address: saved.address ?? '',
    phone: saved.phone ?? '',
  })
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')
  const [savedNotice, setSavedNotice] = useState('')

  const save = useMutation({
    mutationFn: (shop: ShopSettings) => settingsApi.updateShop(shop),
    onSuccess: async () => {
      setSavedNotice('Đã lưu thông tin tiệm.')
      await queryClient.invalidateQueries({ queryKey: settingsQueryKeys.shop })
    },
    onError: (error) => {
      const fieldError = error instanceof ApiError ? fieldErrorByCode[error.code] : undefined
      if (fieldError) {
        showFieldErrors({ [fieldError.field]: fieldError.message })
        return
      }
      setFormError(errorMessageOf(error))
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')
    setSavedNotice('')

    const errors: FieldErrors<ShopField> =
      values.name.trim() === '' ? { name: 'Nhập tên tiệm' } : {}
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    save.mutate({
      name: values.name,
      address: emptyToNull(values.address),
      phone: emptyToNull(values.phone),
    })
  }

  function renderInput(field: ShopField, describedBy: string | undefined, type = 'text') {
    return (
      <input
        ref={inputRef(field)}
        id={`shop-${field}`}
        className="text-input"
        type={type}
        value={values[field]}
        maxLength={maxLength[field]}
        aria-describedby={describedBy}
        // Dấu * của nhãn bị ẩn với trình đọc màn hình; ô bắt buộc báo bằng thuộc tính này
        aria-required={field === 'name'}
        aria-invalid={fieldErrors[field] !== undefined}
        onChange={(event) => {
          const { value } = event.target
          // Đang sửa tiếp là có thay đổi chưa lưu: bỏ câu "Đã lưu"
          setSavedNotice('')
          setValues((current) => ({ ...current, [field]: value }))
        }}
      />
    )
  }

  return (
    <form className="form" noValidate onSubmit={handleSubmit}>
      <RequiredField id="shop-name" label="Tên tiệm" error={fieldErrors.name}>
        {(describedBy) => renderInput('name', describedBy)}
      </RequiredField>
      <OptionalField id="shop-address" label="Địa chỉ" error={fieldErrors.address}>
        {(describedBy) => renderInput('address', describedBy)}
      </OptionalField>
      <OptionalField id="shop-phone" label="Số điện thoại" error={fieldErrors.phone}>
        {(describedBy) => renderInput('phone', describedBy, 'tel')}
      </OptionalField>
      {/* Luôn có trong trang để trình đọc màn hình đọc câu mới */}
      <p className="form-error" role="alert">
        {formError}
      </p>
      <p className="form-success" role="status">
        {savedNotice}
      </p>
      {/* T24: form ngắn, nút chính ngay dưới ô cuối */}
      <button type="submit" className="button-primary full-width" disabled={save.isPending}>
        {save.isPending ? 'Đang lưu…' : 'Lưu'}
      </button>
    </form>
  )
}
