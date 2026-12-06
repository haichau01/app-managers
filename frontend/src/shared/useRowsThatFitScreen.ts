import { useEffect, useLayoutEffect, useState, type RefObject } from 'react'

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

/**
 * Máy tính: số dòng mỗi trang để danh sách nằm gọn một màn, không phải cuộn.
 * Điện thoại cuộn bình thường nên giữ `mobileRows`.
 * Dòng nên cao bằng nhau (chữ dài cắt bớt), vì chỉ đo dòng đầu.
 * `itemCount`: số dòng sau lọc; đổi thì đo lại (danh sách trống có dòng, thanh chuyển trang hiện, ẩn).
 */
export function useRowsThatFitScreen(
  listRef: RefObject<HTMLElement | null>,
  mobileRows: number,
  itemCount: number,
): number {
  const [rows, setRows] = useState(mobileRows)
  const [resizeCount, setResizeCount] = useState(0)

  useEffect(() => {
    function remeasure() {
      setResizeCount((count) => count + 1)
    }
    window.addEventListener('resize', remeasure)
    return () => {
      window.removeEventListener('resize', remeasure)
    }
  }, [])

  // Đo trước khi hiện lên màn để không thấy danh sách nhảy. Có cả `rows`: đổi số dòng thì thanh
  // chuyển trang có thể hiện ra, đo lại một lần; số không đổi thì React dừng
  useLayoutEffect(() => {
    const next = measureRows(listRef.current, mobileRows)
    if (next !== null) {
      setRows(next)
    }
  }, [listRef, mobileRows, itemCount, resizeCount, rows])

  return rows
}

function measureRows(list: HTMLElement | null, mobileRows: number): number | null {
  if (window.innerWidth < desktopMinWidth) {
    return mobileRows
  }
  const firstRow = list?.firstElementChild
  const parent = list?.parentElement
  // Danh sách trống: chưa đo được, giữ số cũ
  if (!list || !firstRow || !parent) {
    return null
  }
  const rowGap = parseFloat(getComputedStyle(list).rowGap) || 0
  const rowStep = firstRow.getBoundingClientRect().height + rowGap
  const pagination = parent.querySelector('.pagination')
  // Chưa có thanh chuyển trang (một trang) thì chừa bằng một dòng
  const paginationHeight = pagination?.getBoundingClientRect().height ?? rowStep
  const parentGap = parseFloat(getComputedStyle(parent).rowGap) || 0
  const content = list.closest('.app-content')
  const contentPadding = content ? parseFloat(getComputedStyle(content).paddingBottom) || 0 : 0

  return rowsThatFit({
    viewportHeight: window.innerHeight,
    listTop: list.getBoundingClientRect().top + window.scrollY,
    reservedBelow: parentGap + paginationHeight + contentPadding,
    rowStep,
    rowGap,
  })
}
