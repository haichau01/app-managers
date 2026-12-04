import { useSyncExternalStore } from 'react'

function subscribe(onChange: () => void): () => void {
  window.addEventListener('online', onChange)
  window.addEventListener('offline', onChange)
  return () => {
    window.removeEventListener('online', onChange)
    window.removeEventListener('offline', onChange)
  }
}

function isOnline(): boolean {
  return navigator.onLine
}

/**
 * Máy có mạng hay không, theo trình duyệt. Có mạng chưa chắc tới được máy chủ:
 * lỗi NETWORK_UNAVAILABLE khi gọi API mới là dấu hiệu chắc chắn.
 */
export function useOnlineStatus(): boolean {
  return useSyncExternalStore(subscribe, isOnline)
}
