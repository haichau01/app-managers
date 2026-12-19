import { keepPreviousData, useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { queryScreenState } from './screen-state/queryScreenState'
import type { ScreenState } from './screen-state/ScreenState'
import { useRowsThatFitScreen } from './useRowsThatFitScreen'

/** Trang cần lấy: số trang từ 1 và số dòng mỗi trang, như máy chủ nhận (`page`, `pageSize`). */
export interface PageRequest {
  readonly page: number
  readonly pageSize: number
}

/** Số dòng mỗi trang máy chủ dùng khi không gửi `pageSize`; điện thoại tải thêm mỗi lần chừng này. */
export const defaultPageSize = 50

/** Thêm `page`, `pageSize` vào đường dẫn; bỏ khi là mặc định cho gọn. */
export function setPageParams(query: URLSearchParams, request: PageRequest) {
  if (request.page > 1) {
    query.set('page', String(request.page))
  }
  if (request.pageSize !== defaultPageSize) {
    query.set('pageSize', String(request.pageSize))
  }
}

interface ListPage {
  readonly items: readonly unknown[]
  readonly page: number
  readonly pageSize: number
}

interface PagedListOptions<TPage extends ListPage> {
  /** Khoá của danh sách theo bộ lọc; đổi khoá thì về trang 1. */
  queryKey: readonly unknown[]
  fetchPage: (request: PageRequest, signal: AbortSignal) => Promise<TPage>
  /** Tổng số dòng mọi trang; mỗi API đặt tên khác nhau. */
  totalCountOf: (page: TPage) => number
  staleTime?: number
}

/** Một dòng của trang. */
type ItemOf<TPage extends ListPage> = TPage['items'][number]

export interface PagedList<TPage extends ListPage> {
  state: ScreenState<readonly ItemOf<TPage>[]>
  /** Trang đầu (điện thoại) hoặc trang đang xem (máy tính), để lấy tổng, như tổng nợ. */
  firstPage: TPage | undefined
  retry: () => void
  /** Máy tính: một trang vừa màn, mọi dòng cao bằng nhau (danh sách theo ngày bỏ tiêu đề ngày, 8.4). */
  isDesktop: boolean
  listRef: (list: HTMLElement | null) => void
  /** Máy tính: thanh chuyển trang. */
  pagination: {
    page: number
    pageSize: number
    totalItems: number
    onChange: (page: number) => void
  } | null
  /** Điện thoại: nút Xem thêm. */
  loadMore: { isLoading: boolean; load: () => void } | null
}

/**
 * Danh sách theo trang của máy chủ (8.4). Máy tính: một trang vừa một màn, có thanh chuyển trang.
 * Điện thoại: cuộn và bấm Xem thêm, các trang nối tiếp nhau.
 */
export function usePagedList<TPage extends ListPage>({
  queryKey,
  fetchPage,
  totalCountOf,
  staleTime,
}: PagedListOptions<TPage>): PagedList<TPage> {
  const { rows, isDesktop, listRef } = useRowsThatFitScreen(defaultPageSize)
  const listKey = JSON.stringify(queryKey)
  const [chosenPage, setChosenPage] = useState({ listKey, page: 1 })
  // Đổi bộ lọc thì danh sách khác, bắt đầu lại từ trang 1
  const page = chosenPage.listKey === listKey ? chosenPage.page : 1

  const onePage = useQuery({
    queryKey: [...queryKey, 'page', page, rows],
    queryFn: ({ signal }) => fetchPage({ page, pageSize: rows }, signal),
    enabled: isDesktop,
    staleTime,
    // Đang tải trang khác thì giữ trang cũ cho đỡ nháy; đổi bộ lọc thì không giữ, kẻo tưởng là kết quả mới
    placeholderData: (previous, previousQuery) =>
      previousQuery && JSON.stringify(previousQuery.queryKey.slice(0, queryKey.length)) === listKey
        ? keepPreviousData(previous)
        : undefined,
  })
  const morePages = useInfiniteQuery({
    queryKey,
    queryFn: ({ pageParam, signal }) =>
      fetchPage({ page: pageParam, pageSize: defaultPageSize }, signal),
    initialPageParam: 1,
    getNextPageParam: (lastPage) =>
      lastPage.page * lastPage.pageSize < totalCountOf(lastPage) ? lastPage.page + 1 : undefined,
    enabled: !isDesktop,
    staleTime,
  })

  if (isDesktop) {
    const shown = onePage.data
    // Phóng to cửa sổ hay dữ liệu bớt đi thì trang đang xem có thể không còn: về trang cuối, không hiện màn trống
    const lastPage = shown ? Math.max(1, Math.ceil(totalCountOf(shown) / rows)) : page
    if (page > lastPage) {
      setChosenPage({ listKey, page: lastPage })
    }
    return {
      // Lần đầu máy chủ trả trang 50 dòng trước khi đo xong: chỉ hiện số dòng vừa màn
      state: itemsState(queryScreenState(onePage), (data) => data.items.slice(0, rows)),
      firstPage: shown,
      retry: () => void onePage.refetch(),
      isDesktop,
      listRef,
      pagination: shown
        ? {
            page,
            pageSize: rows,
            totalItems: totalCountOf(shown),
            onChange: (nextPage) => {
              setChosenPage({ listKey, page: nextPage })
            },
          }
        : null,
      loadMore: null,
    }
  }

  return {
    state: itemsState(queryScreenState(morePages), (data) =>
      data.pages.flatMap((loaded): ItemOf<TPage>[] => [...loaded.items]),
    ),
    firstPage: morePages.data?.pages[0],
    retry: () => void morePages.refetch(),
    isDesktop,
    listRef,
    pagination: null,
    loadMore: morePages.hasNextPage
      ? {
          isLoading: morePages.isFetchingNextPage,
          load: () => void morePages.fetchNextPage(),
        }
      : null,
  }
}

/** Đổi dữ liệu trang sang các dòng cần hiện; không có dòng nào là trống. */
function itemsState<TData, TItem>(
  state: ScreenState<TData>,
  itemsOf: (data: TData) => readonly TItem[],
): ScreenState<readonly TItem[]> {
  if (state.kind !== 'ready') {
    return state
  }
  const items = itemsOf(state.data)
  return items.length === 0 ? { kind: 'empty' } : { kind: 'ready', data: items }
}
