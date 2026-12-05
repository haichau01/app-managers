import { selectAllOnFocus } from '../../../../shared/form/selectAllOnFocus'
import { FieldLayout } from '../../../../shared/form/FieldLayout'
import { OptionalField } from '../../../../shared/form/OptionalField'
import { RequiredField } from '../../../../shared/form/RequiredField'
import { formatMoney, groupThousands, moneyInputDigits } from '../../../../shared/format/money'
import type { CategorySummary } from '../categories/categoriesApi'
import { toCategoryRows } from '../categories/categoryTree'
import {
  maxNameLength,
  maxUnitLength,
  previewDiscountedPrice,
  unitSuggestions,
  type ProductField,
  type ProductFormValues,
} from './productFormValues'
import type { DiscountType } from './productsApi'

interface ProductFormFieldsProps {
  /** Tiền tố id các ô, để trang có hai form không trùng id. */
  idPrefix: string
  values: ProductFormValues
  categories: readonly CategorySummary[]
  errors: Partial<Record<ProductField, string>>
  inputRef: (field: ProductField) => (element: HTMLElement | null) => void
  hasSameName: boolean
  onChange: (values: ProductFormValues) => void
}

/** Các ô của form M11 theo thứ tự ở bố cục form; Ảnh (P3) và Theo dõi tồn kho (T35) chưa có. */
export function ProductFormFields({
  idPrefix,
  values,
  categories,
  errors,
  inputRef,
  hasSameName,
  onChange,
}: ProductFormFieldsProps) {
  const id = (field: string) => `${idPrefix}-${field}`
  const change = (changed: Partial<ProductFormValues>) => {
    onChange({ ...values, ...changed })
  }

  return (
    <>
      <RequiredField id={id('name')} label="Tên sản phẩm" error={errors.name}>
        {(describedBy) => (
          <>
            <input
              ref={inputRef('name')}
              id={id('name')}
              className="text-input"
              type="text"
              value={values.name}
              maxLength={maxNameLength}
              autoComplete="off"
              aria-describedby={describedBy}
              aria-required="true"
              aria-invalid={errors.name !== undefined}
              onChange={(event) => {
                change({ name: event.target.value })
              }}
            />
            {/* 5.2: trùng tên trong thư mục chỉ cảnh báo vàng, vẫn lưu được */}
            {hasSameName && (
              <p className="product-warning" role="status">
                Đã có sản phẩm cùng tên trong thư mục này. Vẫn lưu được.
              </p>
            )}
          </>
        )}
      </RequiredField>
      <CategoryField
        id={id('category')}
        categories={categories}
        value={values.categoryId}
        error={errors.categoryId}
        inputRef={inputRef('categoryId')}
        onChange={(categoryId) => {
          change({ categoryId })
        }}
      />
      <RequiredField
        id={id('sale-price')}
        label="Giá bán (đ)"
        hint={values.requiresPriceAtSale ? 'Giá gợi ý; giá thật nhập khi bán' : undefined}
        error={errors.salePrice}
      >
        {(describedBy) => (
          <MoneyInput
            id={id('sale-price')}
            value={values.salePrice}
            inputRef={inputRef('salePrice')}
            describedBy={describedBy}
            isRequired
            isInvalid={errors.salePrice !== undefined}
            onChange={(salePrice) => {
              change({ salePrice })
            }}
          />
        )}
      </RequiredField>
      {/* 5.2: bật Nhập giá khi bán thì ẩn giảm giá mặc định (T34: lưu thì xoá) */}
      {!values.requiresPriceAtSale && (
        <DiscountFields
          idPrefix={idPrefix}
          values={values}
          errors={errors}
          inputRef={inputRef}
          onChange={change}
        />
      )}
      <DiscountedPriceView values={values} />
      <OptionalField
        id={id('unit')}
        label="Đơn vị"
        hint="Chọn gợi ý hoặc tự gõ, tối đa 20 ký tự"
        error={errors.unit}
      >
        {(describedBy) => (
          <>
            <input
              ref={inputRef('unit')}
              id={id('unit')}
              className="text-input"
              type="text"
              list={id('unit-suggestions')}
              value={values.unit}
              maxLength={maxUnitLength}
              autoComplete="off"
              aria-describedby={describedBy}
              aria-invalid={errors.unit !== undefined}
              onChange={(event) => {
                change({ unit: event.target.value })
              }}
            />
            <datalist id={id('unit-suggestions')}>
              {unitSuggestions.map((unit) => (
                <option key={unit} value={unit} />
              ))}
            </datalist>
          </>
        )}
      </OptionalField>
      <Switch
        id={id('fractional')}
        label="Cho phép số lượng lẻ"
        hint="Ví dụ bán 5,5 lít nhớt. Tắt thì chỉ bán số nguyên"
        checked={values.allowsFractionalQuantity}
        onChange={(allowsFractionalQuantity) => {
          change({ allowsFractionalQuantity })
        }}
      />
      <Switch
        id={id('price-at-sale')}
        label="Nhập giá khi bán"
        hint="Cho công việc phát sinh: mỗi lần bán nhập giá riêng, không có giảm giá mặc định"
        checked={values.requiresPriceAtSale}
        onChange={(requiresPriceAtSale) => {
          change({ requiresPriceAtSale })
        }}
      />
      <OptionalField
        id={id('cost-price')}
        label="Giá vốn một đơn vị (đ)"
        hint="Để tính lợi nhuận trong báo cáo. Bỏ trống là 0"
        error={errors.costPrice}
      >
        {(describedBy) => (
          <input
            ref={inputRef('costPrice')}
            id={id('cost-price')}
            className="text-input number-input"
            type="text"
            inputMode="decimal"
            onFocus={selectAllOnFocus}
            value={values.costPrice}
            autoComplete="off"
            aria-describedby={describedBy}
            aria-invalid={errors.costPrice !== undefined}
            onChange={(event) => {
              change({ costPrice: event.target.value })
            }}
          />
        )}
      </OptionalField>
    </>
  )
}

interface CategoryFieldProps {
  id: string
  categories: readonly CategorySummary[]
  value: number | null
  error?: string
  inputRef: (element: HTMLElement | null) => void
  onChange: (categoryId: number | null) => void
}

// Giá trị của lựa chọn "chưa chọn"; select chỉ giữ chuỗi
const noCategoryValue = ''

/** Thư mục cha hoặc con đều đặt sản phẩm được (F39); con ghi kèm tên cha để phân biệt con trùng tên. */
function CategoryField({ id, categories, value, error, inputRef, onChange }: CategoryFieldProps) {
  const nameById = new Map(categories.map((category) => [category.id, category.name]))
  const labelOf = (category: CategorySummary) =>
    category.parentId === null
      ? category.name
      : `${nameById.get(category.parentId) ?? ''} › ${category.name}`

  return (
    <RequiredField id={id} label="Thư mục" error={error}>
      {(describedBy) => (
        <select
          ref={inputRef}
          id={id}
          className="text-input"
          value={value === null ? noCategoryValue : String(value)}
          aria-describedby={describedBy}
          aria-required="true"
          aria-invalid={error !== undefined}
          onChange={(event) => {
            const selected = event.target.value
            onChange(selected === noCategoryValue ? null : Number(selected))
          }}
        >
          <option value={noCategoryValue}>Chọn thư mục</option>
          {toCategoryRows(categories).map(({ category }) => (
            <option key={category.id} value={String(category.id)}>
              {labelOf(category)}
            </option>
          ))}
        </select>
      )}
    </RequiredField>
  )
}

interface DiscountFieldsProps {
  idPrefix: string
  values: ProductFormValues
  errors: Partial<Record<ProductField, string>>
  inputRef: (field: ProductField) => (element: HTMLElement | null) => void
  onChange: (changed: Partial<ProductFormValues>) => void
}

const discountTypeLabels: Readonly<Record<DiscountType, string>> = { AMOUNT: 'VNĐ', PERCENT: '%' }

/** Giảm giá mặc định trên một đơn vị: chọn VNĐ hay %, rồi nhập mức giảm. Để trống là không giảm. */
function DiscountFields({ idPrefix, values, errors, inputRef, onChange }: DiscountFieldsProps) {
  const valueId = `${idPrefix}-discount-value`

  return (
    <fieldset className="product-discount">
      <legend className="field-label">Giảm giá</legend>
      <div className="segmented">
        {(Object.keys(discountTypeLabels) as DiscountType[]).map((discountType) => (
          <label key={discountType} className="segmented-option">
            <input
              type="radio"
              name={`${idPrefix}-discount-type`}
              value={discountType}
              checked={values.discountType === discountType}
              onChange={() => {
                // Đổi kiểu thì mức cũ không còn nghĩa (10.000 VNĐ không phải 10.000%)
                onChange({ discountType, discountValue: '' })
              }}
            />
            <span>{discountTypeLabels[discountType]}</span>
          </label>
        ))}
      </div>
      <FieldLayout
        id={valueId}
        label={values.discountType === 'AMOUNT' ? 'Mức giảm (đ)' : 'Mức giảm (%)'}
        hint={
          values.discountType === 'AMOUNT'
            ? 'Từ 0 đến giá bán. Để trống là không giảm'
            : 'Từ 0 đến 100, tối đa 2 số lẻ. Để trống là không giảm'
        }
        error={errors.discountValue}
      >
        {(describedBy) =>
          values.discountType === 'AMOUNT' ? (
            <MoneyInput
              id={valueId}
              value={values.discountValue}
              inputRef={inputRef('discountValue')}
              describedBy={describedBy}
              isRequired={false}
              isInvalid={errors.discountValue !== undefined}
              onChange={(discountValue) => {
                onChange({ discountValue })
              }}
            />
          ) : (
            <input
              ref={inputRef('discountValue')}
              id={valueId}
              className="text-input number-input"
              type="text"
              inputMode="decimal"
              onFocus={selectAllOnFocus}
              value={values.discountValue}
              autoComplete="off"
              aria-describedby={describedBy}
              aria-invalid={errors.discountValue !== undefined}
              onChange={(event) => {
                onChange({ discountValue: event.target.value })
              }}
            />
          )
        }
      </FieldLayout>
    </fieldset>
  )
}

/** Giá sau giảm chỉ để xem (M11); máy chủ tính lại khi lưu. */
function DiscountedPriceView({ values }: { values: ProductFormValues }) {
  const preview = previewDiscountedPrice(values)

  return (
    <div className="product-discounted-price" aria-live="polite">
      <span className="field-label">Giá sau giảm</span>
      <span className="product-discounted-value">{previewText(preview)}</span>
    </div>
  )
}

function previewText(preview: ReturnType<typeof previewDiscountedPrice>): string {
  switch (preview.kind) {
    case 'NO_PRICE':
      return 'Nhập giá bán để xem'
    case 'INVALID_DISCOUNT':
      return 'Mức giảm chưa đúng'
    case 'PRICE':
      return preview.hasDiscount
        ? formatMoney(preview.price)
        : `${formatMoney(preview.price)} (không giảm)`
  }
}

interface MoneyInputProps {
  id: string
  value: string
  inputRef: (element: HTMLElement | null) => void
  describedBy: string | undefined
  isRequired: boolean
  isInvalid: boolean
  onChange: (digits: string) => void
}

/** Ô tiền tự chèn dấu chấm ngăn nghìn (8.5); giữ trong form chỉ chữ số. */
function MoneyInput({
  id,
  value,
  inputRef,
  describedBy,
  isRequired,
  isInvalid,
  onChange,
}: MoneyInputProps) {
  return (
    <input
      ref={inputRef}
      id={id}
      className="text-input number-input"
      type="text"
      inputMode="numeric"
      onFocus={selectAllOnFocus}
      value={groupThousands(value)}
      autoComplete="off"
      aria-describedby={describedBy}
      aria-required={isRequired}
      aria-invalid={isInvalid}
      onChange={(event) => {
        onChange(moneyInputDigits(event.target.value))
      }}
    />
  )
}

interface SwitchProps {
  id: string
  label: string
  hint: string
  checked: boolean
  onChange: (checked: boolean) => void
}

/** Công tắc bật/tắt, cả dòng bấm được, cao từ 48 px (8.3). */
function Switch({ id, label, hint, checked, onChange }: SwitchProps) {
  const hintId = `${id}-hint`

  return (
    <div className="field">
      <label className="switch" htmlFor={id}>
        <span className="switch-label">{label}</span>
        <input
          id={id}
          type="checkbox"
          role="switch"
          checked={checked}
          aria-describedby={hintId}
          onChange={(event) => {
            onChange(event.target.checked)
          }}
        />
      </label>
      <p id={hintId} className="note">
        {hint}
      </p>
    </div>
  )
}
