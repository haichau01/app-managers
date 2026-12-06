import { useEffect, useState } from 'react'

/** Giá trị chỉ đổi sau khi ngừng gõ một lúc, để ô tìm không gọi máy chủ sau mỗi chữ. */
export function useDebouncedValue<TValue>(value: TValue, delayMs: number): TValue {
  const [debounced, setDebounced] = useState(value)
  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebounced(value)
    }, delayMs)
    return () => {
      window.clearTimeout(timer)
    }
  }, [value, delayMs])
  return debounced
}
