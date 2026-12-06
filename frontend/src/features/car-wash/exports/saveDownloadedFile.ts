import type { DownloadedFile } from '../../../shared/api/httpClient'

// Trình duyệt cần thời gian bắt đầu tải trước khi bỏ địa chỉ tạm của file
const revokeDelayMilliseconds = 1_000

/**
 * Máy tính: tải file về như bình thường. Điện thoại: mở bảng chia sẻ của máy để gửi hoặc lưu file (M19).
 * Máy không chia sẻ được file thì tải về.
 */
export async function saveDownloadedFile({ blob, fileName }: DownloadedFile): Promise<void> {
  const file = new File([blob], fileName, { type: blob.type })
  // Trình duyệt cũ không có canShare
  if (isTouchScreen() && 'canShare' in navigator && navigator.canShare({ files: [file] })) {
    try {
      await navigator.share({ files: [file] })
      return
    } catch (error) {
      // Người dùng đóng bảng chia sẻ: không tải thêm
      if (error instanceof DOMException && error.name === 'AbortError') {
        return
      }
    }
  }
  downloadThroughLink(blob, fileName)
}

function isTouchScreen(): boolean {
  return window.matchMedia('(pointer: coarse)').matches
}

function downloadThroughLink(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  link.click()
  window.setTimeout(() => {
    URL.revokeObjectURL(url)
  }, revokeDelayMilliseconds)
}
