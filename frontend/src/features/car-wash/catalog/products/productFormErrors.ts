import { ApiError } from '../../../../shared/api/ApiError'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import type { ProductField } from './productFormValues'

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (docs/design/glossary.md). INVALID_PRICE dùng cho cả giá bán
// lẫn giá vốn nên báo chung cho form
const fieldByCode: Readonly<Record<string, ProductField>> = {
  INVALID_NAME: 'name',
  CATEGORY_NOT_FOUND: 'categoryId',
  INVALID_DISCOUNT: 'discountValue',
  INVALID_UNIT: 'unit',
}

const invalidNameMessage = 'Nhập tên hàng hoá, tối đa 100 ký tự'

/** Lỗi khi lưu hàng hoá: thuộc ô nào thì báo dưới ô đó, còn lại báo chung cho form. */
export function productFormError(
  error: unknown,
): { field: ProductField; message: string } | { field: null; message: string } {
  if (!(error instanceof ApiError)) {
    return { field: null, message: errorMessageOf(error) }
  }
  const field = fieldByCode[error.code] ?? null
  const message = error.code === 'INVALID_NAME' ? invalidNameMessage : errorMessageOf(error)
  return { field, message }
}
