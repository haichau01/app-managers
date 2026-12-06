import { describe, expect, it } from 'vitest'
import type { SalesProduct } from '../salesApi'
import {
  createDraftOrder,
  draftOrderReducer,
  priceDraft,
  toOrderRequest,
  type DraftOrder,
} from './draftOrder'

const package7: SalesProduct = {
  id: 1,
  code: 'SP000004',
  categoryId: 10,
  name: 'Trọn gói 7',
  unaccentedName: 'tron goi 7',
  salePrice: 100_000,
  discountType: 'PERCENT',
  discountAmount: null,
  discountPercent: '10',
  discountedPrice: 90_000,
  unit: 'lần',
  allowsFractionalQuantity: false,
  requiresPriceAtSale: false,
  stockQuantity: null,
}

const oil: SalesProduct = {
  ...package7,
  id: 2,
  name: 'Nhớt (lít)',
  salePrice: 280_000,
  discountType: 'AMOUNT',
  discountAmount: 10_000,
  discountPercent: null,
  discountedPrice: 270_000,
  unit: 'lít',
  allowsFractionalQuantity: true,
}

const extraWork: SalesProduct = {
  ...package7,
  id: 3,
  name: 'Công việc phát sinh',
  salePrice: 10_000,
  discountType: null,
  discountPercent: null,
  discountedPrice: 10_000,
  requiresPriceAtSale: true,
}

function lineAt(draft: DraftOrder, index: number) {
  const line = draft.lines[index]
  if (line === undefined) {
    throw new Error(`Đơn không có dòng ${String(index)}`)
  }
  return line
}

function emptyDraft(): DraftOrder {
  return createDraftOrder(1, '6f1c3a52-6a4e-4c8e-9a3c-5c1e2b9f0a11')
}

describe('draftOrderReducer', () => {
  it('thêm sản phẩm áp giảm giá mặc định (4.2)', () => {
    const draft = draftOrderReducer(emptyDraft(), {
      type: 'addProduct',
      product: package7,
      key: 'a',
    })

    expect(draft.lines).toHaveLength(1)
    expect(draft.lines[0]?.discount).toEqual({ type: 'PERCENT', percent: '10' })
    expect(draft.lines[0]?.quantity).toBe('1')
  })

  it('bấm + lần nữa thì tăng số lượng dòng đó (5.3)', () => {
    let draft = draftOrderReducer(emptyDraft(), { type: 'addProduct', product: oil, key: 'a' })
    draft = draftOrderReducer(draft, {
      type: 'updateLine',
      line: { ...lineAt(draft, 0), quantity: '5.5' },
    })
    draft = draftOrderReducer(draft, { type: 'addProduct', product: oil, key: 'b' })

    expect(draft.lines).toHaveLength(1)
    expect(draft.lines[0]?.quantity).toBe('6.5')
  })

  it('sản phẩm nhập giá khi bán luôn tạo dòng mới (F08)', () => {
    let draft = draftOrderReducer(emptyDraft(), {
      type: 'addProduct',
      product: extraWork,
      key: 'a',
    })
    draft = draftOrderReducer(draft, { type: 'addProduct', product: extraWork, key: 'b' })

    expect(draft.lines.map((line) => line.key)).toEqual(['a', 'b'])
  })

  it('hoàn tác xoá dòng đưa dòng về đúng chỗ (M05)', () => {
    let draft = draftOrderReducer(emptyDraft(), { type: 'addProduct', product: package7, key: 'a' })
    draft = draftOrderReducer(draft, { type: 'addProduct', product: oil, key: 'b' })
    const removed = lineAt(draft, 0)
    draft = draftOrderReducer(draft, { type: 'removeLine', key: 'a' })
    draft = draftOrderReducer(draft, { type: 'restoreLine', line: removed, index: 0 })

    expect(draft.lines.map((line) => line.key)).toEqual(['a', 'b'])
  })

  it('mở thanh toán lần sau giữ mã lần thanh toán cũ (4.3)', () => {
    let draft = draftOrderReducer(emptyDraft(), { type: 'startPayment', paymentAttemptId: 'first' })
    draft = draftOrderReducer(draft, { type: 'startPayment', paymentAttemptId: 'second' })

    expect(draft.paymentAttemptId).toBe('first')
  })
})

describe('priceDraft', () => {
  // NT04, 6.2: đơn mẫu
  it('ra đúng số của đơn mẫu', () => {
    let draft = draftOrderReducer(emptyDraft(), { type: 'addProduct', product: package7, key: 'a' })
    draft = draftOrderReducer(draft, { type: 'addProduct', product: oil, key: 'b' })
    draft = draftOrderReducer(draft, {
      type: 'updateLine',
      line: { ...lineAt(draft, 1), quantity: '5.5' },
    })
    draft = draftOrderReducer(draft, {
      type: 'setOrderDiscount',
      discount: { type: 'AMOUNT', amount: 75_000 },
    })

    const result = priceDraft(draft)

    expect(result.ok && result.price.amountDue).toBe(1_500_000n)
  })
})

describe('toOrderRequest', () => {
  it('gửi chuỗi trống thành null và giữ phiên bản đã lưu', () => {
    const draft = draftOrderReducer(
      { ...emptyDraft(), saved: { orderId: 9, orderCode: 'DH000009', version: 3 } },
      { type: 'addProduct', product: package7, key: 'a' },
    )

    const request = toOrderRequest(draft)

    expect(request.version).toBe(3)
    expect(request.licensePlate).toBeNull()
    expect(request.lines[0]).toMatchObject({
      productId: 1,
      quantity: '1',
      unitPrice: 100_000,
      discountType: 'PERCENT',
      discountPercent: '10',
      note: null,
    })
  })
})
