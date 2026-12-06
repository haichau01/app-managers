import { describe, expect, it } from 'vitest'
import { rowsThatFit } from './useRowsThatFitScreen'

describe('rowsThatFit', () => {
  it('counts rows that fit below the list top without the gap after the last row', () => {
    // 1000 - 200 - 100 + 8 = 708; 708 / 58 = 12,2
    const rows = rowsThatFit({
      viewportHeight: 1000,
      listTop: 200,
      reservedBelow: 100,
      rowStep: 58,
      rowGap: 8,
    })

    expect(rows).toBe(12)
  })

  it('shows at least one row on a very short window', () => {
    const rows = rowsThatFit({
      viewportHeight: 300,
      listTop: 280,
      reservedBelow: 100,
      rowStep: 58,
      rowGap: 8,
    })

    expect(rows).toBe(1)
  })
})
