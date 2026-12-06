/**
 * Ref cho hàng cuộn ngang (.filter-scroll): lăn bánh xe chuột lên xuống thì hàng cuộn ngang,
 * vì chuột thường không có cuộn ngang. Hết hàng thì để trang cuộn như bình thường.
 */
export function scrollHorizontallyWithWheel(element: HTMLElement | null) {
  if (element === null) {
    return
  }

  function onWheel(event: WheelEvent) {
    const isVerticalWheel = Math.abs(event.deltaY) > Math.abs(event.deltaX)
    if (!isVerticalWheel || element === null) {
      return
    }
    const maxScrollLeft = element.scrollWidth - element.clientWidth
    const isAtStart = element.scrollLeft <= 0
    const isAtEnd = element.scrollLeft >= maxScrollLeft
    const cannotScrollFurther = (event.deltaY < 0 && isAtStart) || (event.deltaY > 0 && isAtEnd)
    if (cannotScrollFurther) {
      return
    }
    event.preventDefault()
    element.scrollLeft += event.deltaY
  }

  // passive: false để chặn được trang cuộn dọc; onWheel của React luôn passive nên không chặn được
  element.addEventListener('wheel', onWheel, { passive: false })
  return () => {
    element.removeEventListener('wheel', onWheel)
  }
}
