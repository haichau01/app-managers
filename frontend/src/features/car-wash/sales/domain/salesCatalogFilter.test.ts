import { describe, expect, it } from 'vitest'
import type { SalesCatalog, SalesProduct } from '../salesApi'
import { childCategories, visibleProducts } from './salesCatalogFilter'

function product(
  id: number,
  name: string,
  unaccentedName: string,
  categoryId: number,
): SalesProduct {
  return {
    id,
    code: `SP${String(id).padStart(6, '0')}`,
    categoryId,
    name,
    unaccentedName,
    salePrice: 10_000,
    discountType: null,
    discountAmount: null,
    discountPercent: null,
    discountedPrice: 10_000,
    unit: null,
    allowsFractionalQuantity: false,
    requiresPriceAtSale: false,
    stockQuantity: null,
  }
}

const catalog: SalesCatalog = {
  categories: [
    { id: 1, parentId: null, name: 'Rửa xe', sortOrder: 1 },
    { id: 2, parentId: null, name: 'Nhớt', sortOrder: 2 },
    { id: 3, parentId: 1, name: 'Ô tô', sortOrder: 1 },
  ],
  products: [
    product(10, 'Trọn gói 4', 'tron goi 4', 3),
    product(11, 'Xịt gầm', 'xit gam', 1),
    product(12, 'Nhớt (lít)', 'nhot (lit)', 2),
  ],
}

describe('visibleProducts', () => {
  // TC F10: tìm không dấu "nhot" ra "Nhớt"
  it('tìm không dấu trong mọi danh mục', () => {
    expect(
      visibleProducts(catalog, { parentId: 1, childId: null }, 'nhot').map((p) => p.id),
    ).toEqual([12])
  })

  it('tìm theo mã', () => {
    expect(
      visibleProducts(catalog, { parentId: null, childId: null }, 'sp000011').map((p) => p.id),
    ).toEqual([11])
  })

  // F39: danh mục cha gồm cả các con
  it('danh mục cha gồm hàng hoá của danh mục con', () => {
    expect(visibleProducts(catalog, { parentId: 1, childId: null }, '').map((p) => p.id)).toEqual([
      10, 11,
    ])
  })

  it('chọn danh mục con chỉ lấy hàng hoá của con', () => {
    expect(visibleProducts(catalog, { parentId: 1, childId: 3 }, '').map((p) => p.id)).toEqual([10])
  })
})

describe('childCategories', () => {
  it('chỉ có khi danh mục đang chọn có con', () => {
    expect(childCategories(catalog, 1).map((c) => c.id)).toEqual([3])
    expect(childCategories(catalog, 2)).toEqual([])
  })
})
