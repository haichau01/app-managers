import type { KeyboardEvent } from 'react'

/** Enter (phím Tiếp ở điện thoại) sang ô kế, không gửi form giữa chừng; ô cuối thì đóng bàn phím. */
export function goToNextInputOnEnter(event: KeyboardEvent<HTMLFormElement>) {
  if (event.key !== 'Enter' || !(event.target instanceof HTMLInputElement)) {
    return
  }
  event.preventDefault()
  const inputs = [
    ...event.currentTarget.querySelectorAll<HTMLInputElement>('input.text-input:not([readonly])'),
  ]
  const next = inputs[inputs.indexOf(event.target) + 1]
  if (next) {
    next.focus()
  } else {
    event.target.blur()
  }
}
