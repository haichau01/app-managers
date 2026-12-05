import { describe, expect, it } from 'vitest'
import { combineScreenStates } from './combineScreenStates'
import type { ScreenState } from './ScreenState'

const ready = <T>(data: T): ScreenState<T> => ({ kind: 'ready', data })

describe('combineScreenStates', () => {
  it('đủ hai nguồn thì ghép dữ liệu', () => {
    expect(combineScreenStates(ready(1), ready('a'), (n, s) => `${String(n)}${s}`)).toEqual(
      ready('1a'),
    )
  })

  it('nguồn đầu chưa xong thì hiện trạng thái của nguồn đầu', () => {
    const state = combineScreenStates({ kind: 'loading' }, { kind: 'offline' }, () => 0)

    expect(state).toEqual({ kind: 'loading' })
  })

  it('nguồn đầu xong, nguồn sau lỗi thì hiện lỗi của nguồn sau', () => {
    const error = new Error('hỏng')

    expect(combineScreenStates(ready(1), { kind: 'error', error }, () => 0)).toEqual({
      kind: 'error',
      error,
    })
  })
})
