import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react'

// Cùng mốc máy tính với CSS (min-width: 1200px)
const desktopMinWidth = 1200

interface ScreenSpace {
  viewportHeight: number
  /** Khoảng từ đầu trang tới dòng đầu danh sách. */
  listTop: number
  /** Chỗ cần chừa dưới danh sách: thanh chuyển trang, khoảng cách, lề dưới. */
  reservedBelow: number
  /** Cao một dòng cộng khoảng cách giữa hai dòng. */
  rowStep: number
  rowGap: number
}

/** Số dòng vừa phần màn hình còn lại, ít nhất 1. */
export function rowsThatFit({
  viewportHeight,
  listTop,
  reservedBelow,
  rowStep,
  rowGap,
}: ScreenSpace): number {
  // Dòng cuối không cần khoảng cách phía dưới, nên cộng lại một khoảng
  const available = viewportHeight - listTop - reservedBelow + rowGap
  return Math.max(1, Math.floor(available / rowStep))
}

export interface RowsThatFitScreen {
  rows: number
  isDesktop: boolean
  /** Gắn vào thẻ danh sách (`ul`, `ol`) để đo. */
  listRef: (list: HTMLElement | null) => void
}

/**
 * Máy tính: số dòng mỗi trang để danh sách nằm gọn một màn, không phải cuộn (8.4).
 * Điện thoại cuộn bình thường nên giữ `mobileRows`.
 * Dòng nên cao bằng nhau (chữ dài cắt bớt), vì chỉ đo một dòng.
 * Máy tính: đặt luôn chiều cao tối thiểu cho danh sách để phần bên dưới không nhảy lên khi trang ít dòng.
 */
export function useRowsThatFitScreen(mobileRows: number): RowsThatFitScreen {
  const [rows, setRows] = useState(mobileRows)
  const [isDesktop, setIsDesktop] = useState(isDesktopWidth)
  const listElement = useRef<HTMLElement | null>(null)
  // Danh sách hiện ra, mất đi (đang tải, trống) thì gắn lại theo dõi cỡ
  const [listMountCount, setListMountCount] = useState(0)
  // Đổi cỡ cửa sổ hay phần quanh danh sách đổi cao (thanh chuyển trang hiện, ẩn) thì vẽ lại để đo lại
  const [layoutChangeCount, setLayoutChangeCount] = useState(0)
  const listRef = useCallback((element: HTMLElement | null) => {
    listElement.current = element
    setListMountCount((count) => count + 1)
  }, [])

  useEffect(() => {
    function remeasure() {
      setIsDesktop(isDesktopWidth())
      setLayoutChangeCount((count) => count + 1)
    }
    window.addEventListener('resize', remeasure)
    const parent = listElement.current?.parentElement
    // jsdom trong test không có ResizeObserver
    const observer =
      parent && typeof ResizeObserver !== 'undefined' ? new ResizeObserver(remeasure) : null
    if (parent) {
      observer?.observe(parent)
    }
    return () => {
      window.removeEventListener('resize', remeasure)
      observer?.disconnect()
    }
  }, [listMountCount])

  // Đo trước khi hiện lên màn để không thấy danh sách nhảy; số không đổi thì React dừng
  useLayoutEffect(() => {
    const list = listElement.current
    const size = measureList(list, mobileRows)
    // Danh sách chưa hiện (đang tải, trống): chưa đo được, giữ số cũ
    if (!list || size === null) {
      return
    }
    list.style.minHeight = size.minHeight
    setRows(size.rows)
  }, [listMountCount, mobileRows, layoutChangeCount])

  return { rows, isDesktop, listRef }
}

function isDesktopWidth(): boolean {
  return window.innerWidth >= desktopMinWidth
}

interface ListSize {
  rows: number
  /** Trống là để danh sách cao theo nội dung. */
  minHeight: string
}

function measureList(list: HTMLElement | null, mobileRows: number): ListSize | null {
  if (!isDesktopWidth()) {
    return { rows: mobileRows, minHeight: '' }
  }
  const firstRow = list?.firstElementChild
  const parent = list?.parentElement
  if (!list || !firstRow || !parent) {
    return null
  }
  const rowGap = parseFloat(getComputedStyle(list).rowGap) || 0
  // Dòng đầu có thể thiếu đường kẻ trên nên thấp hơn; đo dòng thứ hai nếu có
  const measuredRow = list.children[1] ?? firstRow
  const rowStep = measuredRow.getBoundingClientRect().height + rowGap
  // Danh sách đang ẩn (hoặc trình duyệt chưa dàn trang) thì chưa đo được
  if (rowStep <= 0) {
    return null
  }
  const pagination = parent.querySelector(':scope > .pagination')
  // Chưa có thanh chuyển trang (một trang) thì chừa bằng một dòng
  const paginationHeight = pagination?.getBoundingClientRect().height ?? rowStep
  const parentGap = parseFloat(getComputedStyle(parent).rowGap) || 0
  const content = list.closest('.app-content')
  const contentPadding = content ? parseFloat(getComputedStyle(content).paddingBottom) || 0 : 0

  const rows = rowsThatFit({
    viewportHeight: window.innerHeight,
    listTop: list.getBoundingClientRect().top + window.scrollY,
    reservedBelow: parentGap + paginationHeight + contentPadding,
    rowStep,
    rowGap,
  })
  // Danh sách luôn cao đủ một trang, để thanh chuyển trang đứng yên cả ở trang cuối ít dòng
  return { rows, minHeight: `${String(rows * rowStep - rowGap)}px` }
}
