import { ApiError, ClientErrorCode, CommonErrorCode } from './ApiError'

// Câu chung khi lỗi máy chủ (mục 7.0)
export const serverErrorMessage = 'Chưa thực hiện được. Vui lòng thử lại.'

export const networkUnavailableMessage = 'Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.'

// Phiên hết hoặc bị khoá giữa chừng: app về M01 kèm câu này (mục 3.3)
export const sessionExpiredMessage = 'Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.'

// Một chỗ cho câu tiếng Việt theo mã lỗi (mục 4 thiết kế source base). Thêm mã nghiệp vụ khi làm màn dùng nó
const messageByCode: Readonly<Record<string, string>> = {
  [ClientErrorCode.networkUnavailable]: networkUnavailableMessage,
  VALIDATION_FAILED: 'Thông tin nhập chưa đúng. Kiểm tra các ô báo đỏ.',
  NOT_FOUND: 'Không tìm thấy dữ liệu này. Có thể đã bị xoá hoặc đổi.',
  [CommonErrorCode.unauthenticated]: sessionExpiredMessage,
  [CommonErrorCode.forbidden]: 'Bạn không có quyền làm việc này.',
  // Đăng nhập, đổi mật khẩu (M01, F01): câu theo M01
  INVALID_CREDENTIALS: 'Tên đăng nhập hoặc mật khẩu không đúng',
  LOGIN_TEMPORARILY_LOCKED: 'Đã nhập sai 5 lần. Thử lại sau 15 phút hoặc nhờ đặt lại mật khẩu',
  USER_LOCKED: 'Tài khoản đã bị khoá, liên hệ chủ tiệm',
  TOO_MANY_ATTEMPTS: 'Thử quá nhiều lần. Đợi 15 phút rồi thử lại',
  CURRENT_PASSWORD_WRONG: 'Mật khẩu hiện tại không đúng',
  PASSWORD_TOO_SHORT: 'Mật khẩu mới phải có ít nhất 8 ký tự',
  PASSWORD_TOO_LONG: 'Mật khẩu mới chỉ được tối đa 128 ký tự',
  // Cài đặt, người dùng, nhật ký (M20)
  LAST_OWNER: 'Tiệm phải còn ít nhất một chủ tiệm đang dùng',
  CANNOT_CHANGE_SELF:
    'Không tự khoá, tự đổi vai trò hay tự đặt lại mật khẩu của mình. Nhờ chủ tiệm khác làm',
  USER_NOT_FOUND: 'Không tìm thấy người dùng này',
  INVALID_DATE_RANGE: 'Ngày bắt đầu phải trước hoặc bằng ngày kết thúc',
  // Thư mục (M10): câu theo M10
  CATEGORY_NOT_FOUND: 'Không tìm thấy thư mục này. Có thể máy khác vừa xoá',
  CATEGORY_NAME_TAKEN: 'Đã có thư mục cùng tên ở đây',
  INVALID_PARENT_CATEGORY:
    'Không chuyển được: thư mục chỉ có 2 cấp, thư mục đang có con không vào thư mục khác được',
  CATEGORY_HAS_CHILDREN: 'Thư mục còn thư mục con. Hãy chuyển hoặc xoá thư mục con trước',
  CATEGORY_HAS_PRODUCTS: 'Thư mục còn sản phẩm. Hãy chuyển sản phẩm hoặc ẩn thư mục',
  CATEGORY_HAS_SALES: 'Thư mục đã có hàng bán nên không xoá được, chỉ ẩn được',
  // Sản phẩm (M11): câu theo mục 5.2
  PRODUCT_NOT_FOUND: 'Không tìm thấy sản phẩm này. Có thể máy khác vừa xoá',
  PRODUCT_HAS_SALES: 'Sản phẩm đã có trong đơn nên không xoá được, chỉ ngừng bán được',
  INVALID_PRICE: 'Giá bán từ 0 đến 999.999.999đ; giá vốn từ 0, tối đa 4 số lẻ',
  INVALID_DISCOUNT: 'Giảm giá VNĐ từ 0 đến giá bán; giảm % từ 0 đến 100, tối đa 2 số lẻ',
  INVALID_UNIT: 'Đơn vị tối đa 20 ký tự',
}

/** Câu báo lỗi cho người dùng. Lỗi không phải ApiError là lỗi lập trình: báo câu chung, không lộ chi tiết. */
export function errorMessageOf(error: unknown): string {
  if (!(error instanceof ApiError)) {
    return serverErrorMessage
  }
  return errorMessageForCode(error.code)
}

/** Câu theo mã lỗi, cho chỗ React tự phát hiện cùng lỗi mà máy chủ cũng báo (ví dụ khoảng ngày ngược). */
export function errorMessageForCode(code: string): string {
  return messageByCode[code] ?? serverErrorMessage
}
