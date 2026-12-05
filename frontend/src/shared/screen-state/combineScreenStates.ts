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
  return { kind: 'ready', data: combine(first.data, second.data) }
}
