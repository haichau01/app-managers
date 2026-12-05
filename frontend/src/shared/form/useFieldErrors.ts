import { useRef, useState } from 'react'
import { flushSync } from 'react-dom'

export type FieldErrors<TField extends string> = Partial<Record<TField, string>>

/**
 * Lỗi dưới từng ô của một form. Báo lỗi thì đưa focus về ô sai đầu tiên theo thứ tự trên màn,
 * sau khi câu lỗi đã vẽ, để trình đọc màn hình đọc kèm lỗi (aria-describedby).
 */
export function useFieldErrors<TField extends string>(fieldOrder: readonly TField[]) {
  const [fieldErrors, setFieldErrors] = useState<FieldErrors<TField>>({})
  const inputs = useRef(new Map<TField, HTMLElement>())

  function inputRef(field: TField) {
    return (element: HTMLElement | null) => {
      if (element) {
        inputs.current.set(field, element)
      } else {
        inputs.current.delete(field)
      }
    }
  }

  function showFieldErrors(errors: FieldErrors<TField>) {
    flushSync(() => {
      setFieldErrors(errors)
    })
    const firstInvalid = fieldOrder.find((field) => errors[field] !== undefined)
    if (firstInvalid) {
      inputs.current.get(firstInvalid)?.focus()
    }
  }

  return { fieldErrors, showFieldErrors, inputRef }
}
