import { DeleteRentalItem } from '../DeleteRentalItem'
import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../../shared/form/useFieldErrors'
import { Sheet } from '../../../shared/sheet/Sheet'
import { rentalApi, type ServiceFee, type ServiceFeeBasis } from '../rentalApi'
import { hasErrors, missingFieldErrors, serverFieldErrors } from '../rentalForm'
import { ChoiceField, SubmitArea } from '../RentalFormParts'
import { choicesOf, serviceFeeBasisLabels } from '../rentalLabels'
import { useRefreshRental } from '../useRental'
import { usePropertyScope } from './usePropertyScope'

type FeeField = 'name' | 'unitPrice'

const fieldOrder: readonly FeeField[] = ['name', 'unitPrice']

const requiredMessages: Readonly<Record<FeeField, string>> = {
  name: 'Nhập tên phí',
  unitPrice: 'Nhập đơn giá',
}

const maxNameLength = 50

interface ServiceFeeSheetProps {
  /** Bỏ trống khi thêm phí mới. */
  fee?: ServiceFee
  onClose: () => void
}

/** Thêm, sửa, ngừng dùng một phí dịch vụ (PF02). Phí không xoá, để hoá đơn cũ còn tên. */
export function ServiceFeeSheet({ fee, onClose }: ServiceFeeSheetProps) {
  const { property, canWrite } = usePropertyScope()
  const refresh = useRefreshRental()
  const [values, setValues] = useState<Record<FeeField, string>>({
    name: fee?.name ?? '',
    unitPrice: fee ? String(fee.unitPrice) : '',
  })
  const [basis, setBasis] = useState<ServiceFeeBasis>(fee?.basis ?? 'PER_ROOM')
  const [isActive, setIsActive] = useState(fee?.isActive ?? true)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)

  const save = useMutation({
    mutationFn: () => {
      const input = { name: values.name, basis, unitPrice: Number(values.unitPrice), isActive }
      return fee
        ? rentalApi.updateServiceFee(property.id, fee.id, input)
        : rentalApi.createServiceFee(property.id, input)
    },
    onSuccess: async () => {
      await refresh()
      onClose()
    },
    onError: (error) => {
      showFieldErrors(feeFieldErrors(error) ?? {})
    },
  })
  const formError = save.error && feeFieldErrors(save.error) === undefined ? save.error : null

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = missingFieldErrors(values, requiredMessages)
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      save.mutate()
    }
  }

  return (
    <Sheet
      title={fee ? 'Sửa phí dịch vụ' : 'Thêm phí dịch vụ'}
      onClose={() => {
        // Đang gửi thì không đóng: đóng rồi máy chủ báo lỗi thì không ai thấy
        if (!save.isPending) {
          onClose()
        }
      }}
    >
      <form className="form" noValidate onSubmit={handleSubmit}>
        <RequiredField id="fee-name" label="Tên phí" hint="Ví dụ: Rác" error={fieldErrors.name}>
          {(describedBy) => (
            <input
              ref={inputRef('name')}
              id="fee-name"
              className="text-input"
              type="text"
              maxLength={maxNameLength}
              autoComplete="off"
              value={values.name}
              aria-describedby={describedBy}
              aria-required="true"
              aria-invalid={fieldErrors.name !== undefined}
              onChange={(event) => {
                setValues({ ...values, name: event.target.value })
              }}
            />
          )}
        </RequiredField>
        <ChoiceField
          name="fee-basis"
          legend="Thu theo"
          choices={choicesOf(serviceFeeBasisLabels)}
          value={basis}
          onChange={setBasis}
        />
        <RequiredField
          id="fee-unit-price"
          label={`Đơn giá (đ/${serviceFeeBasisLabels[basis].toLowerCase()})`}
          error={fieldErrors.unitPrice}
        >
          {(describedBy) => (
            <MoneyInput
              id="fee-unit-price"
              value={values.unitPrice}
              inputRef={inputRef('unitPrice')}
              describedBy={describedBy}
              isRequired
              isInvalid={fieldErrors.unitPrice !== undefined}
              onChange={(unitPrice) => {
                setValues({ ...values, unitPrice })
              }}
            />
          )}
        </RequiredField>
        <label className="switch">
          <input
            type="checkbox"
            checked={isActive}
            onChange={(event) => {
              setIsActive(event.target.checked)
            }}
          />
          Đang dùng
        </label>
        <SubmitArea
          label="Lưu"
          isPending={save.isPending}
          error={formError}
          isReadOnly={!canWrite}
        />
      </form>
      {fee && canWrite && (
        <DeleteRentalItem
          kind="SERVICE_FEE"
          entityId={fee.id}
          label="Xoá phí"
          name={fee.name}
          onDeleted={onClose}
        />
      )}
    </Sheet>
  )
}

function feeFieldErrors(error: unknown): FieldErrors<FeeField> | undefined {
  const errors = serverFieldErrors<FeeField>(error, {
    INVALID_NAME: 'name',
    INVALID_UNIT_PRICE: 'unitPrice',
  })
  // Câu chung của INVALID_UNIT_PRICE là của rửa xe (phải lớn hơn 0); phí dịch vụ được bằng 0
  return errors?.unitPrice === undefined ? errors : { unitPrice: 'Đơn giá từ 0 đến 999.999.999đ' }
}
