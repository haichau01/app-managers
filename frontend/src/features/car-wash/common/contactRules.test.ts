import { describe, expect, it } from 'vitest'
import { contactErrorsOf, normalizedLicensePlate, phoneDigitsOf } from './contactRules'

describe('contactRules', () => {
  it('bỏ dấu cách, chấm, gạch ngang trong số điện thoại', () => {
    expect(phoneDigitsOf('090 123.45-67')).toBe('0901234567')
  })

  it('số điện thoại 9–11 chữ số; trống thì hợp lệ', () => {
    expect(contactErrorsOf('', '0901')).toEqual({ phone: 'Số điện thoại gồm 9–11 chữ số' })
    expect(contactErrorsOf('', '')).toEqual({})
  })

  it('biển số tối đa 15 ký tự, viết hoa', () => {
    expect(contactErrorsOf('51A-123.45-6789-0', '').licensePlate).toBeDefined()
    expect(normalizedLicensePlate(' 51a-123.45 ')).toBe('51A-123.45')
  })
})
