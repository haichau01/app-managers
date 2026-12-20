import { ApiError } from '../../../../shared/api/ApiError'
import { errorMessageOf } from '../../../../shared/api/errorMessages'

export type CategoryField = 'name' | 'parentId'

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (docs/design/glossary.md)
const fieldByCode: Readonly<Record<string, CategoryField>> = {
  INVALID_NAME: 'name',
  CATEGORY_NAME_TAKEN: 'name',
  INVALID_PARENT_CATEGORY: 'parentId',
}

const invalidNameMessage = 'Nhập tên danh mục, tối đa 50 ký tự'

export const emptyNameMessage = 'Nhập tên danh mục'

/** Lỗi khi lưu danh mục: thuộc ô nào thì báo dưới ô đó, còn lại báo chung cho form. */
export function categoryFormError(
  error: unknown,
): { field: CategoryField; message: string } | { field: null; message: string } {
  if (!(error instanceof ApiError)) {
    return { field: null, message: errorMessageOf(error) }
  }
  const field = fieldByCode[error.code] ?? null
  const message = error.code === 'INVALID_NAME' ? invalidNameMessage : errorMessageOf(error)
  return { field, message }
}

/** M10: "Danh mục còn 5 hàng hoá. Hãy chuyển hàng hoá hoặc ẩn danh mục". Máy chủ gửi kèm số hàng hoá. */
export function deleteErrorMessage(error: unknown): string {
  if (error instanceof ApiError && error.code === 'CATEGORY_HAS_PRODUCTS') {
    const productCount = error.problem.productCount
    if (typeof productCount === 'number') {
      return `Danh mục còn ${String(productCount)} hàng hoá. Hãy chuyển hàng hoá hoặc ẩn danh mục`
    }
  }
  return errorMessageOf(error)
}
