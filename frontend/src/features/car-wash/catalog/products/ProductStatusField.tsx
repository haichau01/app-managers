import type { ProductFormValues } from './productFormValues'
import { productStatuses, productStatusLabel } from './productLabels'

interface ProductStatusFieldProps {
  values: ProductFormValues
  onChange: (values: ProductFormValues) => void
}

/** Trạng thái khi thêm (F06); sản phẩm đã có thì đổi bằng nút Ngừng bán/Bán lại ở trang sản phẩm. */
export function ProductStatusField({ values, onChange }: ProductStatusFieldProps) {
  return (
    <fieldset className="product-status">
      <legend className="field-label">Trạng thái</legend>
      <div className="segmented">
        {productStatuses.map((status) => (
          <label key={status} className="segmented-option">
            <input
              type="radio"
              name="new-product-status"
              value={status}
              checked={values.status === status}
              onChange={() => {
                onChange({ ...values, status })
              }}
            />
            <span>{productStatusLabel(status)}</span>
          </label>
        ))}
      </div>
      <p className="note">Ngừng bán thì không hiện ở màn bán hàng, vẫn có trong báo cáo cũ.</p>
    </fieldset>
  )
}
