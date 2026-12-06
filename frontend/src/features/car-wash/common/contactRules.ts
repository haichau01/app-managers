/** Quy tắc biển số, số điện thoại, tên khách giống ContactRules của máy chủ (M04, M21). */
export const maxLicensePlateLength = 15
export const maxCustomerNameLength = 100

const phoneDigitsPattern = /^\d{9,11}$/

export interface ContactErrors {
  licensePlate?: string
  phone?: string
}

/** Người dùng hay gõ dấu cách, dấu chấm, gạch ngang giữa các số; máy chủ cũng bỏ các dấu này. */
export function phoneDigitsOf(text: string): string {
  return text.replace(/[\s.-]/g, '')
}

/** Số điện thoại đúng 9–11 chữ số (sau khi bỏ dấu). */
export function isValidPhoneDigits(digits: string): boolean {
  return phoneDigitsPattern.test(digits)
}

export function normalizedLicensePlate(text: string): string {
  return text.trim().toUpperCase()
}

/** Kiểm tra trước khi gửi; máy chủ kiểm tra lại. */
export function contactErrorsOf(licensePlate: string, phone: string): ContactErrors {
  const errors: ContactErrors = {}
  if (licensePlate.trim().length > maxLicensePlateLength) {
    errors.licensePlate = `Biển số tối đa ${String(maxLicensePlateLength)} ký tự`
  }
  const digits = phoneDigitsOf(phone)
  if (digits !== '' && !isValidPhoneDigits(digits)) {
    errors.phone = 'Số điện thoại gồm 9–11 chữ số'
  }
  return errors
}
