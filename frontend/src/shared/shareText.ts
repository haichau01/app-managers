import { isTouchScreen } from './isTouchScreen'

/** SHARED: đã đưa cho bảng chia sẻ của máy. COPIED: đã chép, người dùng tự dán. DISMISSED: người dùng đóng bảng chia sẻ. */
export type ShareOutcome = 'SHARED' | 'COPIED' | 'DISMISSED'

/** Điện thoại: mở bảng chia sẻ của máy (Zalo, tin nhắn...). Máy tính hoặc máy không chia sẻ được: chép chữ để dán. */
export async function shareText(text: string): Promise<ShareOutcome> {
  if (isTouchScreen() && 'share' in navigator) {
    try {
      await navigator.share({ text })
      return 'SHARED'
    } catch (error) {
      if (error instanceof DOMException && error.name === 'AbortError') {
        return 'DISMISSED'
      }
    }
  }
  await navigator.clipboard.writeText(text)
  return 'COPIED'
}
