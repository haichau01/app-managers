import { flushSync } from 'react-dom'

/**
 * Vẽ lỗi dưới các ô rồi đưa focus về ô sai đầu tiên trên màn (7.0, 8.3), để người dùng thấy ngay và trình đọc màn hình
 * đọc kèm lỗi. Dùng cho form tự giữ lỗi hoặc có ô sinh theo dòng (M24); form có thứ tự ô cố định dùng useFieldErrors.
 */
export function showFieldErrorsInForm(form: HTMLFormElement, showErrors: () => void) {
  flushSync(showErrors)
  form.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
}
