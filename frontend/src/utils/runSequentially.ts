export interface SequentialResult<T> {
  item: T
  /** Lỗi của lần gọi cho mục này; `null` khi thành công. */
  error: unknown
  ok: boolean
}

/**
 * Gọi `run` lần lượt cho từng mục, mục sau chỉ bắt đầu khi mục trước xong, và không dừng khi một mục lỗi. Dùng cho
 * thao tác nhiều dòng mà API chỉ có endpoint từng bản ghi (L12: lưu nháp, phát hành từng hóa đơn).
 */
export async function runSequentially<T>(
  items: readonly T[],
  run: (item: T) => Promise<unknown>,
): Promise<SequentialResult<T>[]> {
  const results: SequentialResult<T>[] = []
  for (const item of items) {
    try {
      await run(item)
      results.push({ item, error: null, ok: true })
    } catch (error) {
      results.push({ item, error, ok: false })
    }
  }
  return results
}
