import { ApiError, ClientErrorCode } from './ApiError'

// Câu chung khi lỗi máy chủ (mục 7.0)
export const serverErrorMessage = 'Chưa thực hiện được. Vui lòng thử lại.'

export const networkUnavailableMessage = 'Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.'

// Một chỗ cho câu tiếng Việt theo mã lỗi (mục 4 thiết kế source base). Thêm mã nghiệp vụ khi làm màn dùng nó
const messageByCode: Readonly<Record<string, string>> = {
  [ClientErrorCode.networkUnavailable]: networkUnavailableMessage,
  VALIDATION_FAILED: 'Thông tin nhập chưa đúng. Kiểm tra các ô báo đỏ.',
  NOT_FOUND: 'Không tìm thấy dữ liệu này. Có thể đã bị xoá hoặc đổi.',
}

/** Câu báo lỗi cho người dùng. Lỗi không phải ApiError là lỗi lập trình: báo câu chung, không lộ chi tiết. */
export function errorMessageOf(error: unknown): string {
  if (!(error instanceof ApiError)) {
    return serverErrorMessage
  }
  return messageByCode[error.code] ?? serverErrorMessage
}
