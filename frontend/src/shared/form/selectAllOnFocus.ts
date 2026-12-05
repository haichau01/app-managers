import type { FocusEvent } from 'react'

/** Chạm vào ô số thì chọn hết số cũ, gõ là thay luôn, không phải xoá từng chữ số trên điện thoại (8.3). */
export function selectAllOnFocus(event: FocusEvent<HTMLInputElement>) {
  event.currentTarget.select()
}
