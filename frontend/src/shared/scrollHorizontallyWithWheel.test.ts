import { describe, expect, it } from 'vitest'
import { scrollHorizontallyWithWheel } from './scrollHorizontallyWithWheel'

function scrollRow({ scrollLeft }: { scrollLeft: number }) {
  const row = document.createElement('div')
  Object.defineProperty(row, 'scrollWidth', { value: 500 })
  Object.defineProperty(row, 'clientWidth', { value: 200 })
  row.scrollLeft = scrollLeft
  scrollHorizontallyWithWheel(row)
  return row
}

function wheel(row: HTMLElement, deltaY: number) {
  const event = new WheelEvent('wheel', { deltaY, cancelable: true })
  row.dispatchEvent(event)
  return event
}

describe('scrollHorizontallyWithWheel', () => {
  it('scrolls the row sideways instead of the page when the wheel turns down', () => {
    const row = scrollRow({ scrollLeft: 0 })

    const event = wheel(row, 100)

    expect(row.scrollLeft).toBe(100)
    expect(event.defaultPrevented).toBe(true)
  })

  it('lets the page scroll when the row is already at its end', () => {
    const row = scrollRow({ scrollLeft: 300 })

    const event = wheel(row, 100)

    expect(event.defaultPrevented).toBe(false)
  })

  it('lets the page scroll up when the row is at its start', () => {
    const row = scrollRow({ scrollLeft: 0 })

    const event = wheel(row, -100)

    expect(event.defaultPrevented).toBe(false)
  })
})
