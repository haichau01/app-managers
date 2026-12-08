import { useMutation } from '@tanstack/react-query'
import { useState, type ReactNode, type SubmitEvent } from 'react'
import { OfflineSaveNote } from '../../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { useFieldErrors } from '../../../../shared/form/useFieldErrors'
import { useUnsavedChangesGuard } from '../../../../shared/form/useUnsavedChangesGuard'
import type { CategorySummary } from '../categories/categoriesApi'
import { hasSameNameInCategory } from './productFilters'
import { productFieldOrder, validateProductForm, type ProductFormValues } from './productFormValues'
import { productFormError } from './productFormErrors'
import { ProductFormFields } from './ProductFormFields'
import type { ProductSummary } from './productsApi'
import './products.css'

/** Một nút lưu của form. `save` trả form mới để nhập tiếp, hoặc null khi đã chuyển sang trang khác. */
export interface ProductSaveAction {
  readonly label: string
  readonly pendingLabel: string
  readonly isPrimary: boolean
  readonly save: (values: ProductFormValues) => Promise<ProductFormValues | null>
}

interface ProductFormProps {
  idPrefix: string
  initialValues: ProductFormValues
  categories: readonly CategorySummary[]
  /** Để cảnh báo trùng tên trong danh mục (5.2). */
  products: readonly ProductSummary[]
  /** Hàng hoá đang sửa; trống khi thêm. */
  productId?: number
  /** Hàng theo dõi kho: giá vốn chỉ xem. Thêm mới thì chưa theo dõi. */
  isStockTracked?: boolean
  actions: readonly ProductSaveAction[]
  /** Ô thêm sau các ô chung, ví dụ Trạng thái khi thêm hàng hoá. */
  renderExtraFields?: (
    values: ProductFormValues,
    onChange: (values: ProductFormValues) => void,
  ) => ReactNode
  /** Chữ thêm ngay trên nút lưu, ví dụ ghi chú khi đổi giá. */
  renderNote?: (values: ProductFormValues) => ReactNode
}

/** Form M11 dùng cho Thêm và Sửa: kiểm tra trước khi gửi, lỗi máy chủ báo dưới đúng ô, hỏi lại khi thoát chưa lưu. */
export function ProductForm({
  idPrefix,
  initialValues,
  categories,
  products,
  productId,
  isStockTracked = false,
  actions,
  renderExtraFields,
  renderNote,
}: ProductFormProps) {
  const [baseline, setBaseline] = useState(initialValues)
  const [values, setValues] = useState(initialValues)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(productFieldOrder)
  const [formError, setFormError] = useState('')
  // Sửa hàng hoá cần máy chủ (bảng 4.10)
  const isOnline = useOnlineStatus()
  const hasUnsavedChanges = JSON.stringify(values) !== JSON.stringify(baseline)
  const { prompt, allowLeaving, blockLeaving } = useUnsavedChangesGuard(hasUnsavedChanges)

  const save = useMutation({
    mutationFn: async (action: ProductSaveAction) => {
      // Lưu xong, action chuyển trang ngay bên trong save, nên phải cho phép thoát từ trước
      allowLeaving()
      return action.save(values)
    },
    onSuccess: (nextValues) => {
      if (nextValues) {
        blockLeaving()
        // Lưu và thêm tiếp: form trống mới là mốc "chưa đổi gì"
        setBaseline(nextValues)
        setValues(nextValues)
      }
    },
    onError: (error) => {
      blockLeaving()
      const { field, message } = productFormError(error)
      if (field) {
        showFieldErrors({ [field]: message })
        return
      }
      setFormError(message)
    },
  })

  function submitWith(action: ProductSaveAction) {
    setFormError('')
    const errors = validateProductForm(values)
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }
    save.mutate(action)
  }

  const primaryAction = actions.find((action) => action.isPrimary)
  const secondaryActions = actions.filter((action) => !action.isPrimary)

  function labelOf(action: ProductSaveAction): string {
    return save.isPending && save.variables === action ? action.pendingLabel : action.label
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    if (primaryAction) {
      submitWith(primaryAction)
    }
  }

  return (
    <form className="form product-form" noValidate onSubmit={handleSubmit}>
      {prompt}
      <ProductFormFields
        idPrefix={idPrefix}
        values={values}
        categories={categories}
        errors={fieldErrors}
        inputRef={inputRef}
        hasSameName={hasSameNameInCategory(products, { ...values, id: productId })}
        isStockTracked={isStockTracked}
        onChange={setValues}
      />
      {renderExtraFields?.(values, setValues)}
      {renderNote?.(values)}
      <p className="form-error" role="alert">
        {formError}
      </p>
      <OfflineSaveNote isOnline={isOnline} />
      {secondaryActions.map((action) => (
        <button
          key={action.label}
          type="button"
          className="button full-width"
          disabled={!isOnline || save.isPending}
          onClick={() => {
            submitWith(action)
          }}
        >
          {labelOf(action)}
        </button>
      ))}
      {/* Con trực tiếp của form để dính dưới màn khi cuộn form dài (M11: Lưu cố định dưới) */}
      {primaryAction && (
        <button
          type="submit"
          className="button-primary full-width sticky-action"
          disabled={!isOnline || save.isPending}
        >
          {labelOf(primaryAction)}
        </button>
      )}
    </form>
  )
}
