type SessionExpiredListener = () => void

const listeners = new Set<SessionExpiredListener>()

/**
 * Nghe khi máy chủ báo phiên đăng nhập đã hết (401) ở bất kỳ API nào, để app đưa về màn đăng nhập (M01).
 * shared không biết về đăng nhập nên chỉ báo tin; app quyết định làm gì. Trả về hàm thôi nghe.
 */
export function onSessionExpired(listener: SessionExpiredListener): () => void {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

export function notifySessionExpired(): void {
  for (const listener of listeners) {
    listener()
  }
}
