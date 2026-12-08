import { describe, expect, it } from 'vitest'
import {
  changesSellingPrice,
  emptyProductForm,
  previewDiscountedPrice,
  productFormFrom,
  toProductRequest,
  validateProductForm,
  type ProductFormValues,
} from './productFormValues'
import type { ProductSummary } from './productsApi'

function form(overrides: Partial<ProductFormValues>): ProductFormValues {
  return { ...emptyProductForm(1), name: 'Trọn gói 7', salePrice: '100000', ...overrides }
}

const saved: ProductSummary = {
  id: 7,
  code: 'SP000004',
  categoryId: 1,
  name: 'Trọn gói 7',
  unaccentedName: 'tron goi 7',
  salePrice: 100_000,
  discountType: 'PERCENT',
  discountAmount: null,
  discountPercent: '33.33',
  discountedPrice: 66_670,
  unit: 'lần',
  allowsFractionalQuantity: false,
  requiresPriceAtSale: false,
  costPrice: '185000.5',
  isStockTracked: false,
  stockQuantity: '0',
  status: 'ON_SALE',
  hasSales: false,
}

describe('giá sau giảm ở form M11', () => {
  it('6.2: 100.000đ giảm 10% còn 90.000đ', () => {
    const preview = previewDiscountedPrice(form({ discountType: 'PERCENT', discountValue: '10' }))

    expect(preview).toEqual({ kind: 'PRICE', price: 90_000n, hasDiscount: true })
  })

  it('phần trăm gõ bằng dấu phẩy', () => {
    const preview = previewDiscountedPrice(
      form({ discountType: 'PERCENT', discountValue: '33,33' }),
    )

    expect(preview).toEqual({ kind: 'PRICE', price: 66_670n, hasDiscount: true })
  })

  it('chưa nhập giá bán thì chưa có gì để xem', () => {
    expect(previewDiscountedPrice(form({ salePrice: '' }))).toEqual({ kind: 'NO_PRICE' })
  })

  it('nhập giá khi bán thì bỏ qua giảm giá (T34)', () => {
    const values = form({ requiresPriceAtSale: true, discountValue: '10000' })

    expect(previewDiscountedPrice(values)).toEqual({
      kind: 'PRICE',
      price: 100_000n,
      hasDiscount: false,
    })
    expect(toProductRequest(values).discountType).toBeNull()
  })

  it('giảm 0đ hoặc 0% coi như không giảm (T38)', () => {
    const zeroAmount = form({ discountType: 'AMOUNT', discountValue: '0' })
    const zeroPercent = form({ discountType: 'PERCENT', discountValue: '0,00' })

    expect(previewDiscountedPrice(zeroAmount)).toEqual({
      kind: 'PRICE',
      price: 100_000n,
      hasDiscount: false,
    })
    expect(previewDiscountedPrice(zeroPercent)).toMatchObject({ hasDiscount: false })
    expect(toProductRequest(zeroAmount).discountType).toBeNull()
    expect(toProductRequest(zeroPercent).discountType).toBeNull()
  })
})

describe('kiểm tra form M11 (mục 5.2)', () => {
  it('thiếu tên, danh mục, giá bán thì báo dưới từng ô', () => {
    const errors = validateProductForm(form({ name: ' ', categoryId: null, salePrice: '' }))

    expect(errors).toEqual({
      name: 'Nhập tên hàng hoá',
      categoryId: 'Chọn danh mục',
      salePrice: 'Nhập giá bán',
    })
  })

  it('giá bán quá 999.999.999đ', () => {
    expect(validateProductForm(form({ salePrice: '1000000000' })).salePrice).toBe(
      'Giá bán tối đa 999.999.999đ',
    )
  })

  it('giảm VNĐ lớn hơn giá bán', () => {
    const errors = validateProductForm(form({ discountType: 'AMOUNT', discountValue: '100001' }))

    expect(errors.discountValue).toBe('Giảm giá VNĐ phải từ 0 đến giá bán')
  })

  it('giảm % quá 2 số lẻ', () => {
    const errors = validateProductForm(form({ discountType: 'PERCENT', discountValue: '10,555' }))

    expect(errors.discountValue).toBe('Giảm giá % từ 0 đến 100, tối đa 2 số lẻ')
  })

  it('giá vốn quá 4 số lẻ hoặc không phải số', () => {
    expect(validateProductForm(form({ costPrice: '1,23456' })).costPrice).toBeDefined()
    expect(validateProductForm(form({ costPrice: 'abc' })).costPrice).toBeDefined()
    expect(validateProductForm(form({ costPrice: '185000,5' })).costPrice).toBeUndefined()
  })

  it('giá vốn có dấu chấm sai chỗ ngăn nghìn thì báo lỗi, không đoán là số lẻ (mục 8.5)', () => {
    expect(validateProductForm(form({ costPrice: '185.5' })).costPrice).toBeDefined()
    expect(validateProductForm(form({ costPrice: '185.000' })).costPrice).toBeUndefined()
  })

  it('giảm % có dấu chấm sai chỗ ngăn nghìn thì báo lỗi', () => {
    const errors = validateProductForm(form({ discountType: 'PERCENT', discountValue: '0.5' }))

    expect(errors.discountValue).toBeDefined()
  })
})

describe('gửi máy chủ', () => {
  it('phần trăm, giá vốn gửi dạng chuỗi dấu chấm; đơn vị trống thành null', () => {
    const request = toProductRequest(
      form({ discountType: 'PERCENT', discountValue: '33,33', costPrice: '185000,5', unit: '  ' }),
    )

    expect(request).toEqual({
      categoryId: 1,
      name: 'Trọn gói 7',
      salePrice: 100_000,
      discountType: 'PERCENT',
      discountAmount: null,
      discountPercent: '33.33',
      unit: null,
      allowsFractionalQuantity: false,
      requiresPriceAtSale: false,
      costPrice: '185000.5',
    })
  })

  it('giá vốn gõ 185.000 gửi là 185 nghìn đồng', () => {
    expect(toProductRequest(form({ costPrice: '185.000' })).costPrice).toBe('185000')
  })

  it('ô mức giảm trống là không giảm; giá vốn trống là 0', () => {
    const request = toProductRequest(form({ discountType: 'AMOUNT', discountValue: '' }))

    expect(request.discountType).toBeNull()
    expect(request.discountAmount).toBeNull()
    expect(request.costPrice).toBe('0')
  })

  it('form sửa điền lại đúng giá trị đã lưu, gửi lại không đổi gì', () => {
    const values = productFormFrom(saved)

    expect(values.discountValue).toBe('33,33')
    expect(values.costPrice).toBe('185.000,5')
    expect(changesSellingPrice(saved, values)).toBe(false)
  })

  it('gõ lại cùng phần trăm có số 0 ở cuối thì không báo đổi giá', () => {
    const values = { ...productFormFrom(saved), discountValue: '33,330' }

    expect(changesSellingPrice(saved, values)).toBe(false)
  })

  it('đổi giá bán thì có ghi chú đổi giá', () => {
    expect(changesSellingPrice(saved, { ...productFormFrom(saved), salePrice: '120000' })).toBe(
      true,
    )
  })
})
