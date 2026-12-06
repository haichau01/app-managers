import { afterEach, describe, expect, it } from 'vitest'
import { closeAppDatabaseForTests } from '../../../../storage/appDatabase'
import { createDraftOrder } from '../domain/draftOrder'
import { draftOrderStore } from './draftOrderStore'

afterEach(async () => {
  await closeAppDatabaseForTests()
  indexedDB.deleteDatabase('app-managers')
})

describe('draftOrderStore', () => {
  // F38: tắt mạng, mở lại app: đơn đang nhập vẫn còn
  it('đọc lại đúng đơn đã lưu', async () => {
    const draft = { ...createDraftOrder(1, 'client-1'), licensePlate: '51A-000.00' }

    await draftOrderStore.save(draft)
    await closeAppDatabaseForTests()

    expect(await draftOrderStore.load(1)).toEqual(draft)
  })

  // Mục 3.3: đơn đang nhập chỉ hiện lại với đúng người đó
  it('không trả đơn của người khác', async () => {
    await draftOrderStore.save(createDraftOrder(1, 'client-1'))

    expect(await draftOrderStore.load(2)).toBeNull()
  })

  it('xoá đơn của một người', async () => {
    await draftOrderStore.save(createDraftOrder(1, 'client-1'))

    await draftOrderStore.clear(1)

    expect(await draftOrderStore.load(1)).toBeNull()
  })

  it('đăng xuất xoá đơn của mọi người trên máy', async () => {
    await draftOrderStore.save(createDraftOrder(1, 'client-1'))
    await draftOrderStore.save(createDraftOrder(2, 'client-2'))

    await draftOrderStore.clearAll()

    expect(await draftOrderStore.load(1)).toBeNull()
    expect(await draftOrderStore.load(2)).toBeNull()
  })
})
