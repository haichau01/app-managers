import { ApiError } from '../../shared/api/ApiError'
import { errorMessageForCode } from '../../shared/api/errorMessages'
import type { FieldErrors } from '../../shared/form/useFieldErrors'

/** Lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó; undefined khi không thuộc ô nào. */
export function serverFieldErrors<TField extends string>(
  error: unknown,
  fieldByCode: Readonly<Record<string, TField>>,
): FieldErrors<TField> | undefined {
  if (!(error instanceof ApiError)) {
    return undefined
  }
  const field = fieldByCode[error.code]
  return field === undefined
    ? undefined
    : ({ [field]: errorMessageForCode(error.code) } as FieldErrors<TField>)
}

/** Các ô bắt buộc đang trống, kèm câu nhắc của từng ô. */
export function missingFieldErrors<TField extends string>(
  values: Readonly<Record<TField, string>>,
  messages: Readonly<Partial<Record<TField, string>>>,
): FieldErrors<TField> {
  const missing = (Object.entries(messages) as [TField, string][]).filter(
    ([field]) => values[field].trim() === '',
  )
  return Object.fromEntries(missing) as FieldErrors<TField>
}

export function hasErrors(errors: object): boolean {
  return Object.keys(errors).length > 0
}

/** Lỗi máy chủ không thuộc ô nào thì báo ở cuối form; null khi đã báo dưới ô hoặc không có lỗi. */
export function errorOutsideFields(
  error: Error | null,
  fieldByCode: Readonly<Record<string, string>>,
): Error | null {
  return serverFieldErrors(error, fieldByCode) === undefined ? error : null
}
