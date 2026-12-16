import { describe, expect, it } from 'vitest'
import { runSequentially } from '@/utils/runSequentially'

describe('runSequentially', () => {
  it('gọi lần lượt, mục sau chờ mục trước xong', async () => {
    const order: string[] = []
    await runSequentially([1, 2, 3], async (n) => {
      order.push(`bắt đầu ${n}`)
      await new Promise((resolve) => setTimeout(resolve, 5 * (4 - n)))
      order.push(`xong ${n}`)
    })
    expect(order).toEqual(['bắt đầu 1', 'xong 1', 'bắt đầu 2', 'xong 2', 'bắt đầu 3', 'xong 3'])
  })

  it('một mục lỗi thì các mục sau vẫn chạy, lỗi gắn đúng mục', async () => {
    const failure = new Error('409')
    const results = await runSequentially(['P101', 'P102', 'P103'], async (room) => {
      if (room === 'P102') throw failure
    })
    expect(results).toEqual([
      { item: 'P101', error: null, ok: true },
      { item: 'P102', error: failure, ok: false },
      { item: 'P103', error: null, ok: true },
    ])
  })
})
