import { useSyncExternalStore } from 'react'

// Cùng mốc máy tính với CSS (mục 8.6)
const desktopMediaQuery = '(min-width: 1200px)'

/** Cho màn có bố cục điện thoại và máy tính khác hẳn nhau (danh sách và bảng). Chỉ khác cách xếp thì dùng CSS. */
export function useIsDesktop(): boolean {
  return useSyncExternalStore(subscribe, () => window.matchMedia(desktopMediaQuery).matches)
}

function subscribe(onChange: () => void): () => void {
  const query = window.matchMedia(desktopMediaQuery)
  query.addEventListener('change', onChange)
  return () => {
    query.removeEventListener('change', onChange)
  }
}
