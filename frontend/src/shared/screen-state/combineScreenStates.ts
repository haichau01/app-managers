import type { ScreenState } from './ScreenState'

/**
 * Màn cần hai nguồn dữ liệu: chỉ sẵn sàng khi đủ cả hai; chưa đủ thì hiện trạng thái của nguồn đầu tiên chưa xong.
 * @param combine Ghép dữ liệu của hai nguồn thành dữ liệu của màn.
 */
export function combineScreenStates<TFirst, TSecond, TData>(
  first: ScreenState<TFirst>,
  second: ScreenState<TSecond>,
  combine: (first: TFirst, second: TSecond) => TData,
): ScreenState<TData> {
  if (first.kind !== 'ready') {
    return first
  }
  if (second.kind !== 'ready') {
    return second
  }
  const staleSince = first.staleSince ?? second.staleSince
  const data = combine(first.data, second.data)
  return staleSince === undefined ? { kind: 'ready', data } : { kind: 'ready', data, staleSince }
}
