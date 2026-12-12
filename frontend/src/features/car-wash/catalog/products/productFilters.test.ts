import { describe, expect, it } from 'vitest'
import type { CategorySummary } from '../categories/categoriesApi'
import { toUnaccentedLowercase } from '../../../../shared/format/search'
import { filterProducts, hasSameNameInCategory } from './productFilters'
import type { ProductSummary } from './productsApi'

const carWash: CategorySummary = {
  id: 1,
  parentId: null,
  name: 'Rửa xe',
  sortOrder: 1,
  isHidden: false,
  onSaleProductCount: 1,
}
const motorbike: CategorySummary = { ...carWash, id: 11, parentId: 1, name: 'Xe máy' }
const oil: CategorySummary = { ...carWash, id: 2, name: 'Nhớt', sortOrder: 2 }

function product(overrides: Partial<ProductSummary>): ProductSummary {
  return {
    id: 1,
    code: 'SP000001',
    categoryId: 1,
    name: 'Trọn gói 7',
    unaccentedName: 'tron goi 7',
    salePrice: 100_000,
    discountType: null,
    discountAmount: null,
    discountPercent: null,
    discountedPrice: 100_000,
    unit: 'lần',
    allowsFractionalQuantity: false,
    requiresPriceAtSale: false,
    costPrice: '0',
    isStockTracked: false,
    stockQuantity: '0',
    status: 'ON_SALE',
    hasSales: false,
    ...overrides,
  }
}

const package7 = product({})
const scooter = product({
  id: 2,
  code: 'SP000002',
  categoryId: 11,
  name: 'Tay ga',
  unaccentedName: 'tay ga',
})
const redOil = product({
  id: 3,
  code: 'SP000003',
  categoryId: 2,
  name: 'Nhớt Đỏ',
  unaccentedName: 'nhot do',
})
const oldOil = product({ ...redOil, id: 4, code: 'SP000004', status: 'DISCONTINUED' })
const all = [package7, scooter, redOil, oldOil]
const categories = [carWash, motorbike, oil]

describe('lọc hàng hoá ở M11', () => {
  it('tìm theo tên không dấu, gõ có dấu hay không đều được', () => {
    const filter = { categoryId: null, status: 'ON_SALE' } as const

    expect(filterProducts(all, categories, { ...filter, search: 'nhot' })).toEqual([redOil])
    expect(filterProducts(all, categories, { ...filter, search: 'Nhớt đỏ' })).toEqual([redOil])
  })

  it('tìm theo mã', () => {
    const found = filterProducts(all, categories, {
      search: 'sp000002',
      categoryId: null,
      status: 'ON_SALE',
    })

    expect(found).toEqual([scooter])
  })

  it('chọn danh mục cha thì gồm cả hàng hoá ở danh mục con (F39)', () => {
    const found = filterProducts(all, categories, { search: '', categoryId: 1, status: 'ON_SALE' })

    expect(found).toEqual([package7, scooter])
  })

  it('chọn danh mục con thì chỉ hàng hoá của danh mục đó', () => {
    const found = filterProducts(all, categories, { search: '', categoryId: 11, status: 'ON_SALE' })

    expect(found).toEqual([scooter])
  })

  it('lọc Ngừng bán chỉ hiện hàng hoá ngừng bán', () => {
    const found = filterProducts(all, categories, {
      search: '',
      categoryId: null,
      status: 'DISCONTINUED',
    })

    expect(found).toEqual([oldOil])
  })
})

describe('cảnh báo trùng tên (mục 5.2)', () => {
  it('cùng danh mục, khác hoa thường là trùng', () => {
    expect(hasSameNameInCategory(all, { name: ' trọn GÓI 7 ', categoryId: 1 })).toBe(true)
  })

  it('khác danh mục thì không trùng', () => {
    expect(hasSameNameInCategory(all, { name: 'Trọn gói 7', categoryId: 2 })).toBe(false)
  })

  it('không so với chính hàng hoá đang sửa', () => {
    expect(hasSameNameInCategory(all, { id: 1, name: 'Trọn gói 7', categoryId: 1 })).toBe(false)
  })

  it('bỏ dấu khác chữ: "Nhot do" không trùng "Nhớt Đỏ"', () => {
    expect(toUnaccentedLowercase('Nhớt Đỏ')).toBe('nhot do')
    expect(hasSameNameInCategory(all, { name: 'Nhot do', categoryId: 2 })).toBe(false)
  })
})
