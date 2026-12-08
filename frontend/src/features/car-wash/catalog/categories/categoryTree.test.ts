import { describe, expect, it } from 'vitest'
import type { CategorySummary } from './categoriesApi'
import { parentChoices, searchCategoryRows, toCategoryRows, visibilityOf } from './categoryTree'

function category(
  id: number,
  name: string,
  parentId: number | null,
  sortOrder: number,
  isHidden = false,
): CategorySummary {
  return { id, name, parentId, sortOrder, isHidden, onSaleProductCount: 0 }
}

const carWash = category(1, 'Rửa xe', null, 1)
const oil = category(2, 'Nhớt', null, 2)
const motorbike = category(11, 'Xe máy', 1, 1)
const car = category(12, 'Ô tô', 1, 2)

describe('searchCategoryRows', () => {
  const rows = toCategoryRows([carWash, oil, motorbike, car])
  const namesFound = (search: string) =>
    searchCategoryRows(rows, search).map((row) => row.category.name)

  it('gõ không dấu vẫn tìm được; con khớp thì hiện kèm cha', () => {
    expect(namesFound('o to')).toEqual(['Rửa xe', 'Ô tô'])
  })

  it('cha khớp thì hiện cả các con', () => {
    expect(namesFound('rua')).toEqual(['Rửa xe', 'Xe máy', 'Ô tô'])
  })

  it('ô tìm trống thì hiện tất cả', () => {
    expect(namesFound('  ')).toEqual(['Rửa xe', 'Xe máy', 'Ô tô', 'Nhớt'])
  })
})

describe('toCategoryRows', () => {
  it('xếp danh mục cấp 1 theo thứ tự, con ngay dưới cha (F39)', () => {
    const rows = toCategoryRows([car, oil, motorbike, carWash])

    expect(rows.map((row) => row.category.name)).toEqual(['Rửa xe', 'Xe máy', 'Ô tô', 'Nhớt'])
  })

  it('ghi vị trí trong nhóm cùng cha để biết còn lên, xuống được không (T32)', () => {
    const rows = toCategoryRows([carWash, oil, motorbike, car])
    const positionOf = (name: string) => {
      const row = rows.find((candidate) => candidate.category.name === name)
      return row && [row.position, row.groupSize]
    }

    expect(positionOf('Rửa xe')).toEqual([1, 2])
    expect(positionOf('Nhớt')).toEqual([2, 2])
    expect(positionOf('Ô tô')).toEqual([2, 2])
  })

  it('cùng thứ tự thì xếp theo id, như máy chủ', () => {
    const rows = toCategoryRows([category(5, 'B', null, 1), category(4, 'A', null, 1)])

    expect(rows.map((row) => row.category.id)).toEqual([4, 5])
  })
})

describe('visibilityOf', () => {
  // T33: con giữ trạng thái riêng, nhưng cha ẩn thì con cũng không hiện ở màn bán hàng
  it('con đang hiện của cha đã ẩn là "ẩn theo danh mục cha"', () => {
    const hiddenParent = { ...carWash, isHidden: true }
    const rows = toCategoryRows([hiddenParent, motorbike])

    expect(rows.map(visibilityOf)).toEqual(['HIDDEN', 'HIDDEN_BY_PARENT'])
  })

  it('con tự ẩn vẫn là "đã ẩn" khi cha đang hiện', () => {
    const rows = toCategoryRows([carWash, { ...motorbike, isHidden: true }])

    expect(rows.map(visibilityOf)).toEqual(['VISIBLE', 'HIDDEN'])
  })
})

describe('parentChoices', () => {
  it('chỉ có danh mục cấp 1, trừ danh mục đang chuyển', () => {
    expect(parentChoices([carWash, oil, motorbike], oil.id).map((choice) => choice.name)).toEqual([
      'Rửa xe',
    ])
  })
})
