import { ApiError, ClientErrorCode, CommonErrorCode } from './ApiError'

// Câu chung khi lỗi máy chủ (mục 7.0)
export const serverErrorMessage = 'Chưa thực hiện được. Vui lòng thử lại.'

export const networkUnavailableMessage = 'Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.'

// Phiên hết hoặc bị khoá giữa chừng: app về M01 kèm câu này (mục 3.3)
export const sessionExpiredMessage = 'Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.'

// Một chỗ cho câu tiếng Việt theo mã lỗi. Thêm mã nghiệp vụ khi làm màn dùng nó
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
    'Không tự khoá, tự đổi vai trò hay tự đặt lại mật khẩu của mình. Nhờ chủ tiệm khác hoặc quản trị làm',
  USER_NOT_FOUND: 'Không tìm thấy người dùng này',
  // Sao lưu (M26)
  INVALID_BACKUP_MODULES: 'Chọn rửa xe, nhà trọ hoặc cả hai',
  BACKUP_ALREADY_RUNNING: 'Đang có một lần tải hoặc nạp bản sao lưu khác. Chờ xong rồi thử lại',
  BACKUP_IMPORT_RUNNING: 'Hệ thống đang nạp dữ liệu, thử lại sau ít phút',
  BACKUP_SYSTEM_BUSY: 'Có máy đang ghi dữ liệu nên chưa nạp được. Chờ ít phút rồi thử lại',
  BACKUP_FILE_UNREADABLE: 'Sai mật khẩu file, hoặc file hỏng, thiếu đuôi',
  BACKUP_MODULE_NOT_IN_FILE: 'File không có phần cần nạp',
  BACKUP_SCHEMA_MISMATCH:
    'File do bản app khác tạo, khác cấu trúc dữ liệu nên không nạp được. Nhờ người vận hành nạp bằng đúng bản app đó',
  BACKUP_SHOP_MISMATCH: 'File này là của tiệm khác',
  BACKUP_ACCOUNTS_MISMATCH: 'Hệ thống có tài khoản không khớp với file nên không nạp được',
  BACKUP_BEFORE_TEST_DATA_RESET: 'Hệ thống đã xoá dữ liệu thử sau khi tạo file này',
  BACKUP_NOT_NEWER:
    'Hệ thống vừa có dữ liệu mới, hoặc file không mới hơn. Đóng bảng này rồi kiểm tra lại file',
  BACKUP_SHOP_NAME_WRONG: 'Tên tiệm gõ lại chưa đúng',
  SHOP_NOT_INITIALIZED: 'Tiệm chưa được khởi tạo, chưa có dữ liệu để sao lưu',
  INVALID_DATE_RANGE: 'Ngày bắt đầu phải trước hoặc bằng ngày kết thúc',
  // Danh mục (M10): câu theo M10
  CATEGORY_NOT_FOUND: 'Không tìm thấy danh mục này. Có thể máy khác vừa xoá',
  CATEGORY_NAME_TAKEN: 'Đã có danh mục cùng tên ở đây',
  INVALID_PARENT_CATEGORY:
    'Không chuyển được: danh mục chỉ có 2 cấp, danh mục đang có con không vào danh mục khác được',
  CATEGORY_HAS_CHILDREN: 'Danh mục còn danh mục con. Hãy chuyển hoặc xoá danh mục con trước',
  CATEGORY_HAS_PRODUCTS: 'Danh mục còn hàng hoá. Hãy chuyển hàng hoá hoặc ẩn danh mục',
  CATEGORY_HAS_SALES: 'Danh mục đã có hàng bán nên không xoá được, chỉ ẩn được',
  // Hàng hoá (M11): câu theo mục 5.2
  PRODUCT_NOT_FOUND: 'Không tìm thấy hàng hoá này. Có thể máy khác vừa xoá',
  PRODUCT_HAS_SALES:
    'Hàng hoá đã có trong đơn hoặc phiếu kho nên không xoá được, chỉ ngừng bán được',
  PRODUCT_STILL_IN_STOCK: 'Hàng hoá còn tồn kho nên chưa xoá được. Hãy kiểm kho về 0 trước',
  INVALID_PRICE: 'Giá bán từ 0 đến 999.999.999đ; giá vốn từ 0, tối đa 4 số lẻ',
  INVALID_DISCOUNT: 'Giảm giá VNĐ từ 0 đến giá bán; giảm % từ 0 đến 100, tối đa 2 số lẻ',
  INVALID_UNIT: 'Đơn vị tối đa 20 ký tự',
  INVALID_NAME: 'Tên không được trống và không vượt số ký tự cho phép',
  // Hình thức thanh toán, tài khoản (M20, M13)
  FUND_NOT_FOUND: 'Không tìm thấy tài khoản này',
  FUND_NAME_TAKEN: 'Đã có quỹ hoặc tài khoản cùng tên',
  INVALID_BANK_DETAILS: 'Tên ngân hàng tối đa 100 ký tự, số tài khoản tối đa 30 ký tự',
  INVALID_DEFAULT_FUND: 'Chọn một tài khoản đang dùng để nhận tiền',
  DEFAULT_FUND_CANNOT_BE_DEACTIVATED:
    'Đây là tài khoản mặc định. Đặt tài khoản khác làm mặc định trước khi ngừng dùng',
  FUND_USED_BY_PAYMENT_METHOD:
    'Có hình thức thanh toán đang nhận tiền vào tài khoản này. Đổi tài khoản của hình thức đó trước',
  PAYMENT_METHOD_NOT_FOUND: 'Không tìm thấy hình thức thanh toán này',
  PAYMENT_METHOD_NAME_TAKEN: 'Đã có hình thức thanh toán cùng tên',
  PAYMENT_METHOD_KIND_LOCKED: 'Hình thức đã dùng để thu tiền nên không đổi loại được',
  EXPENSE_TYPE_NOT_FOUND: 'Không tìm thấy loại chi này. Tải lại trang rồi chọn lại',
  EXPENSE_TYPE_NAME_TAKEN:
    'Đã có loại chi tên này. Không thấy trong danh sách thì vào Cài đặt → Loại chi, bấm Dùng lại',
  EXPENSE_TYPE_INACTIVE: 'Loại chi này đã ngừng dùng. Hãy chọn loại khác',
  LAST_PAYMENT_METHOD: 'Phải còn ít nhất một hình thức thanh toán đang dùng',
  // Sổ quỹ (M12–M14)
  INVALID_FUND_START_DATE:
    'Ngày bắt đầu không được ở tương lai hoặc sau giao dịch đầu tiên của quỹ',
  INVALID_OPENING_BALANCE: 'Số dư ban đầu tối đa ±999.999.999.999đ',
  INVALID_FUND_ENTRY_AMOUNT: 'Số tiền lớn hơn 0, tối đa 999.999.999.999đ',
  INVALID_FUND_ENTRY_TIME: 'Thời gian không được ở tương lai hoặc trước ngày bắt đầu của quỹ',
  SAME_FUND_TRANSFER: 'Hai quỹ phải khác nhau',
  FUND_INACTIVE: 'Quỹ này đã ngừng dùng. Hãy chọn quỹ đang dùng',
  FUND_ENTRY_NOT_FOUND: 'Không tìm thấy phiếu này',
  FUND_ENTRY_NOT_MANUAL: 'Phiếu tự tạo từ chứng từ khác. Muốn huỷ, hãy huỷ chứng từ đó',
  FUND_ENTRY_ALREADY_CANCELLED: 'Phiếu này đã được huỷ',
  TRANSFER_BETWEEN_PROPERTIES: 'Phiếu chuyển quỹ với nhà trọ khác, chỉ quản trị huỷ được',
  IDEMPOTENCY_KEY_REUSED: 'Phiếu đã được lưu trước đó với nội dung khác',
  // Khách hàng (M21)
  CUSTOMER_NOT_FOUND: 'Không tìm thấy khách hàng này',
  DEBTOR_NOT_IDENTIFIABLE: 'Khách được phép nợ phải có số điện thoại hoặc biển số, để tìm lại được',
  CUSTOMER_HAS_DEBT: 'Khách còn nợ. Thu hết nợ trước khi ngừng dùng',
  // Ghi nợ, thu nợ (M06, M22)
  DEBT_NOT_ALLOWED: 'Khách này chưa được phép nợ. Thu đủ tiền hoặc nhờ chủ tiệm',
  DEBTOR_INACTIVE: 'Khách này đã ngừng dùng, không ghi nợ được',
  INVALID_DEBT_COLLECTION_AMOUNT: 'Số tiền thu nợ phải lớn hơn 0',
  DEBT_EXCEEDED: 'Số nợ đã thay đổi. Đã tải lại số nợ mới, kiểm tra rồi thu lại',
  DEBT_RECEIPT_NOT_FOUND: 'Không tìm thấy phiếu thu nợ này',
  DEBT_RECEIPT_ALREADY_CANCELLED: 'Phiếu thu nợ này đã được huỷ',
  DEBT_RECEIPT_ON_CANCELLED_INVOICE:
    'Phiếu đã trừ vào hoá đơn đã huỷ, tiền đã hoàn khi huỷ hoá đơn. Không huỷ phiếu này được',
  // Bán hàng (M03–M09): câu theo màn hình và mục 4.3
  INVALID_QUANTITY: 'Số lượng phải lớn hơn 0, tối đa 9.999,999 và tối đa 3 chữ số sau dấu phẩy',
  FRACTIONAL_QUANTITY_NOT_ALLOWED: 'Hàng hoá này chỉ bán số lượng nguyên',
  INVALID_LINE_DISCOUNT:
    'Giá mới không được cao hơn đơn giá. Cần thu thêm, hãy chọn Công việc phát sinh',
  INVALID_UNIT_PRICE: 'Nhập đơn giá lớn hơn 0',
  INVALID_NOTE: 'Ghi chú tối đa 200 ký tự',
  ORDER_DISCOUNT_TOO_LARGE: 'Giảm giá cả đơn không được vượt tổng thành tiền',
  INVALID_ORDER_DISCOUNT: 'Giảm giá cả đơn: số đồng từ 0, hoặc 0–100% tối đa 2 số lẻ',
  INVALID_LICENSE_PLATE: 'Biển số tối đa 15 ký tự',
  INVALID_PHONE: 'Số điện thoại gồm 9–11 chữ số',
  ORDER_EMPTY: 'Chưa chọn hàng hoá/dịch vụ',
  ORDER_NOT_FOUND: 'Không tìm thấy đơn này',
  ORDER_NOT_DRAFT: 'Đơn không còn lưu tạm: đã được thu tiền hoặc đã huỷ trên máy khác',
  ORDER_VERSION_CONFLICT: 'Đơn đã thay đổi trên máy khác. Tải lại đơn',
  PRICE_CHANGED: 'Giá hàng hoá vừa đổi. Tải lại danh sách hàng hoá rồi kiểm tra đơn',
  ORDER_NOT_VISIBLE: 'Bạn không có quyền xem đơn này',
  ALREADY_PAID: 'Đơn đã được thu tiền trên máy khác. Đừng thu thêm tiền',
  ORDER_CANCELLED: 'Đơn đã bị huỷ, không thu tiền được',
  AMOUNT_MISMATCH: 'Số phải trả đã thay đổi. Tải lại đơn rồi kiểm tra trước khi thu tiền',
  INVALID_PAYMENT: 'Khoản thanh toán chưa đúng. Kiểm tra số tiền từng khoản',
  PAYMENT_SHORT: 'Khách trả chưa đủ. Thu đủ hoặc ghi nợ phần còn thiếu',
  PAYMENT_METHOD_UNAVAILABLE:
    'Hình thức hoặc tài khoản vừa ngừng dùng. Chọn lại hình thức thanh toán',
  NO_RECEIVING_ACCOUNT: 'Chưa có tài khoản nhận tiền',
  PAYMENT_ATTEMPT_REUSED: 'Lần thanh toán này không dùng được. Bấm Hoàn tất lần nữa',
  // Bán khi mất mạng, đơn chờ xử lý (M25, mục 4.10)
  PENDING_ORDER_NOT_FOUND: 'Không tìm thấy đơn chờ xử lý này',
  PENDING_ORDER_ALREADY_RESOLVED: 'Đơn này đã được xử lý trước đó',
  ORDER_ALREADY_PENDING: 'Đơn này đã gửi lên và đang chờ chủ tiệm xử lý. Đừng thu thêm tiền',
  PENDING_ORDER_DISCARDED: 'Chủ tiệm đã bỏ đơn này. Xem lý do ở Đồng bộ đơn',
  INVALID_DISCARD_REASON: 'Lý do bỏ đơn từ 3 đến 200 ký tự',
  OFFLINE_DEBT_NOT_ALLOWED: 'Khi mất mạng không ghi nợ được',
  INVALID_TEMPORARY_CODE: 'Mã tạm của đơn không đúng máy này',
  SOLD_AT_IN_FUTURE: 'Giờ bán ở sau giờ hiện tại. Chọn lại giờ bán',
  SOLD_BEFORE_FUND_START:
    'Giờ bán trước ngày bắt đầu của quỹ. Sửa ngày bắt đầu và số dư ban đầu của quỹ, hoặc chọn lại quỹ, giờ bán',
  NOT_SELLER: 'Đơn của người khác: nhờ chủ tiệm đăng nhập trên máy này để gửi hộ',
  INVALID_CANCEL_REASON: 'Lý do huỷ hoá đơn từ 3 đến 200 ký tự',
  ORDER_ALREADY_CANCELLED: 'Đơn đã được huỷ trước đó',
  ORDER_NOT_COMPLETED: 'Đơn chưa thu tiền. Dùng Huỷ đơn lưu tạm',
  // Thùng rác hoá đơn (F54, PF26)
  ORDER_NOT_INVOICE: 'Chỉ xoá được hoá đơn. Đơn lưu tạm thì dùng Huỷ đơn',
  INVOICE_DELETED: 'Đơn này đã thu tiền và hoá đơn đã bị xoá. Đừng thu thêm tiền',
  INVOICE_CODE_MISMATCH: 'Mã hoá đơn gõ lại chưa đúng',
  INVOICE_SHARES_RECEIPT:
    'Có phiếu thu nợ trả chung cho hoá đơn khác nên chưa xoá được. Huỷ phiếu đó ở trang khách hàng trước',
  INVOICE_TRASH_EXPIRED: 'Hoá đơn đã xoá quá 30 ngày, không khôi phục được nữa',
  BILL_CODE_MISMATCH: 'Mã hoá đơn gõ lại chưa đúng',
  BILL_SHARES_RECEIPT:
    'Có phiếu thu trả chung cho hoá đơn khác nên chưa xoá được. Huỷ phiếu đó ở Sổ quỹ trước',
  BILL_TRASH_EXPIRED: 'Hoá đơn đã xoá quá 30 ngày, không khôi phục được nữa',
  BILL_PERIOD_TAKEN:
    'Phòng đã có hoá đơn khác của tháng này. Xoá hoặc huỷ hoá đơn đó rồi khôi phục lại',
  LEASE_CHANGED_SINCE_DELETION:
    'Hợp đồng hoặc chỉ số đã sửa sau khi xoá, hoá đơn cũ không còn đúng. Vào Chốt chỉ số để tạo hoá đơn mới',
  DELETED_BILL_OF_ENDED_LEASE:
    'Khách đã trả phòng nên không xoá, không khôi phục hoá đơn được. Mở phòng và bấm Huỷ trả phòng trước',
  // Kho (M11, M23, M24)
  STOCK_NOT_EMPTY: 'Chỉ tắt theo dõi được khi tồn bằng 0. Hãy kiểm kho về 0 trước',
  EMPTY_STOCK_DOCUMENT: 'Thêm ít nhất một hàng',
  DUPLICATE_STOCK_LINE: 'Một hàng có hai dòng trong phiếu. Hãy gộp làm một',
  INVALID_STOCK_UNIT_PRICE: 'Giá một đơn vị là số nguyên từ 0 đến 999.999.999đ',
  STOCK_NOT_TRACKED: 'Có hàng vừa tắt theo dõi tồn kho. Tải lại rồi bỏ dòng đó',
  OPENING_STOCK_NOT_ALLOWED:
    'Hàng này đã có tồn ban đầu hoặc phiếu nhập từ lần bật theo dõi này. Hãy dùng Kiểm kho',
  STOCK_DOCUMENT_NOT_FOUND: 'Không tìm thấy phiếu kho này',
  STOCK_DOCUMENT_NOT_PURCHASE: 'Chỉ huỷ được phiếu nhập hàng. Kiểm kho sai thì lập phiếu mới',
  STOCK_DOCUMENT_ALREADY_CANCELLED: 'Phiếu này đã được huỷ',
  // Phòng trọ (PM02, PM05, PM14, PM16)
  PROPERTY_NOT_FOUND: 'Không tìm thấy nhà trọ này',
  PROPERTY_UNDER_MAINTENANCE: 'Nhà trọ đang bảo trì, liên hệ quản trị',
  PROPERTY_CODE_TAKEN: 'Đã có nhà trọ dùng mã này, có thể đang ở Thùng rác',
  INVALID_PROPERTY_CODE: 'Mã nhà trọ gồm 2–4 chữ cái không dấu',
  INVALID_ADDRESS: 'Địa chỉ tối đa 200 ký tự',
  INVALID_ELECTRICITY_PRICE: 'Giá điện từ 0 đến 999.999.999đ',
  INVALID_WATER_PRICE: 'Giá nước từ 0 đến 999.999.999đ',
  INVALID_BILLING_DAY: 'Chọn ngày 1–28 hoặc ngày cuối tháng',
  ROOM_NOT_FOUND: 'Không tìm thấy phòng này',
  ROOM_CODE_TAKEN: 'Đã có phòng dùng mã này',
  ROOM_HAS_LEASES:
    'Phòng đã từng cho thuê nên không xoá được. Không dùng nữa thì đổi sang Đang sửa',
  ROOM_NOT_SETTLED: 'Phòng còn người thuê, còn nợ hoặc còn giữ cọc nên chưa xoá được',
  COUNTERPART_PROPERTY_DELETED:
    'Phiếu này chuyển tiền với nhà trọ đang trong Thùng rác. Khôi phục hoặc xoá hẳn nhà trọ đó rồi huỷ phiếu',
  PROPERTY_CODE_MISMATCH: 'Mã nhà trọ gõ lại chưa đúng',
  FUND_ENTRY_OF_DELETED_ROOM: 'Phiếu thuộc phòng đã xoá nên không huỷ được',
  ROOM_OCCUPIED: 'Phòng đang có người thuê nên không đổi sang đang sửa được',
  INVALID_ROOM_CODE: 'Mã phòng từ 1 đến 20 ký tự',
  INVALID_RENT: 'Giá thuê từ 0 đến 999.999.999đ',
  INVALID_MAX_OCCUPANTS: 'Số người tối đa từ 1 đến 99',
  TENANT_NOT_FOUND: 'Không tìm thấy khách thuê này',
  INVALID_BIRTH_DATE: 'Ngày sinh không được ở tương lai hoặc trước năm 1900',
  INVALID_ID_NUMBER: 'Số CCCD gồm 12 chữ số, hoặc 9 chữ số với CMND cũ',
  INVALID_DOCUMENT_IMAGE: 'Ảnh phải là JPEG, PNG hoặc WebP. Chọn ảnh khác',
  DOCUMENT_IMAGE_TOO_LARGE: 'Ảnh quá 2 MB. Chọn ảnh khác',
  TENANT_IN_ROOM: 'Khách đang ở phòng, chưa xoá ảnh CCCD được',
  LEASE_NOT_FOUND: 'Không tìm thấy hợp đồng này. Có thể khách đã trả phòng',
  ROOM_NOT_VACANT: 'Phòng không còn trống. Quay lại danh sách phòng để xem',
  INVALID_LEASE_DATES: 'Chọn ngày vào',
  INVALID_DEPOSIT: 'Tiền cọc từ 0 đến 999.999.999đ',
  INVALID_OCCUPANT_COUNT: 'Số người từ 1 đến 99, không ít hơn số khách đã ghi tên ở phòng',
  INVALID_VEHICLE_COUNT: 'Số xe từ 0 đến 99',
  INVALID_METER_READING: 'Chỉ số từ 0 đến 9.999.999,9, tối đa 1 số lẻ',
  INVALID_BILLING_PERIOD: 'Chọn tháng làm hoá đơn, không chọn tháng ở tương lai',
  METER_READING_DECREASED: 'Có phòng số mới nhỏ hơn số cũ. Sửa lại số, hoặc ghi thay đồng hồ',
  METER_READING_LOCKED:
    'Có phòng đã có hoá đơn tháng này hoặc tháng sau, không đổi chỉ số được. Muốn sửa thì huỷ hoá đơn đó trước',
  BILL_CHANGED: 'Hoá đơn vừa được sửa ở máy khác. Đóng bảng này, xem lại hoá đơn rồi sửa lại',
  LEASE_ALREADY_BILLED:
    'Hợp đồng đã có hoá đơn, không đổi được ngày vào và chỉ số lúc vào. Muốn sửa thì huỷ hoá đơn trước',
  BILL_NOT_FOUND: 'Không tìm thấy hoá đơn này',
  BILL_ALREADY_CANCELLED: 'Hoá đơn này đã được huỷ',
  BILL_HAS_PAYMENTS: 'Hoá đơn đã thu tiền. Huỷ phiếu thu ở Sổ quỹ trước, rồi mới huỷ hoá đơn',
  BILL_TOTAL_BELOW_PAID:
    'Tổng hoá đơn không được thấp hơn số đã thu. Huỷ phiếu thu ở Sổ quỹ trước rồi sửa',
  INVALID_BILL_ADJUSTMENT:
    'Mỗi khoản cần nội dung tối đa 100 ký tự và số tiền từ 1 đến 999.999.999đ',
  NEGATIVE_BILL_TOTAL: 'Khoản trừ lớn hơn tổng các khoản khác. Tổng hoá đơn không được âm',
  DEPOSIT_EXCEEDED: 'Tiền cọc đang giữ không được quá tiền cọc ghi ở hợp đồng',
  INVALID_MOVE_OUT_DATE: 'Ngày trả không được trước ngày vào hoặc ở tương lai',
  LEASE_ALREADY_ENDED: 'Phòng này đã trả rồi. Mở lại phòng để xem',
  MOVE_OUT_MONTH_BILLED:
    'Phòng đã có hoá đơn của tháng sau ngày trả. Huỷ hoá đơn đó trước, hoặc chọn ngày trả khác',
  MOVE_OUT_AMOUNT_CHANGED: 'Số tiền quyết toán vừa thay đổi. Xem lại số mới rồi bấm lại',
  MOVE_OUT_ALREADY_CANCELLED:
    'Lần trả phòng này đã huỷ, hợp đồng đang hiệu lực. Mở lại phòng để xem',
  DEPOSIT_REFUND_ACTIVE:
    'Huỷ phiếu chi Trả cọc của phòng này ở Sổ quỹ trước, rồi mới huỷ trả phòng',
  ROOM_HAS_NEWER_LEASE: 'Phòng đã có hợp đồng mới, không huỷ lần trả phòng này được',
  LEASE_HAS_BILLS: 'Hợp đồng đã có hoá đơn. Huỷ các hoá đơn đó trước, rồi mới xoá hợp đồng',
  DEPOSIT_SETTLED: 'Tiền cọc này đã quyết toán lúc trả phòng. Huỷ trả phòng trước',
  RENT_REFUND_OF_MOVE_OUT:
    'Phiếu này đi cùng lần trả phòng. Mở phòng và bấm Huỷ trả phòng để huỷ cùng lúc',
  FINAL_BILL: 'Đây là hoá đơn cuối lúc trả phòng. Mở phòng và bấm Huỷ trả phòng để huỷ cùng lúc',
  BILL_OF_ENDED_LEASE:
    'Khách đã trả phòng nên không huỷ hoá đơn được. Muốn huỷ thì mở phòng và bấm Huỷ trả phòng trước',
  SERVICE_FEE_NOT_FOUND: 'Không tìm thấy phí dịch vụ này',
  INVALID_CHOICE: 'Lựa chọn không hợp lệ. Tải lại trang rồi chọn lại',
  ACCOUNT_NOT_ASSIGNABLE: 'Tài khoản này không giao nhà trọ được. Tải lại danh sách rồi chọn lại',
  ACCOUNT_ALREADY_ASSIGNED: 'Người này đã được giao nhà trọ',
}

/** Câu báo lỗi cho người dùng. Lỗi không phải ApiError là lỗi lập trình: báo câu chung, không lộ chi tiết. */
export function errorMessageOf(error: unknown): string {
  if (!(error instanceof ApiError)) {
    return serverErrorMessage
  }
  const message = errorMessageForCode(error.code)
  // Phiếu thu trả chung nhiều hoá đơn: phải biết là phiếu nào mới huỷ được (F54, PF26)
  const { receiptCode } = error.problem
  return typeof receiptCode === 'string' ? `${receiptCode}: ${message}` : message
}

/** Câu theo mã lỗi, cho chỗ React tự phát hiện cùng lỗi mà máy chủ cũng báo (ví dụ khoảng ngày ngược). */
export function errorMessageForCode(code: string): string {
  return messageByCode[code] ?? serverErrorMessage
}
