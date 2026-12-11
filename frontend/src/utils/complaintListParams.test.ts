import { describe, expect, it } from 'vitest'
import {
  parseAdminComplaintFilters,
  parseComplaintFilters,
  toAdminComplaintListParams,
  toAdminComplaintQuery,
  toComplaintQuery,
} from '@/utils/complaintListParams'

describe('bộ lọc của S3', () => {
  const parseOwn = (search: string) => parseComplaintFilters(new URLSearchParams(search))

  it('URL trống thì mọi trạng thái, trang 1', () => {
    expect(parseOwn('')).toEqual({ status: undefined, page: 1 })
  })

  it('trạng thái và trang hợp lệ thì giữ nguyên', () => {
    expect(parseOwn('status=ChoBoSung&page=2')).toEqual({ status: 'ChoBoSung', page: 2 })
  })

  it('giá trị lạ thì coi như mặc định', () => {
    expect(parseOwn('status=all&page=0')).toEqual({ status: undefined, page: 1 })
    expect(parseOwn('status=Sai&page=1.5')).toEqual({ status: undefined, page: 1 })
    expect(parseOwn('page=99999999999').page).toBe(1)
  })

  it('đọc rồi ghi lại URL thì giữ nguyên bộ lọc, bỏ trang 1', () => {
    expect(toComplaintQuery(parseOwn('status=DaXuLy&page=3')).toString()).toBe('status=DaXuLy&page=3')
    expect(toComplaintQuery({ status: undefined, page: 1 }).toString()).toBe('')
  })
})

const parse = (search: string) => parseAdminComplaintFilters(new URLSearchParams(search))

describe('bộ lọc của AD5', () => {
  it('URL trống thì gọi API với hai trạng thái cần Admin xử lý', () => {
    expect(toAdminComplaintListParams(parse('')).status).toEqual(['ChoXuLy', 'DangXemXet'])
  })

  it('status=all thì không gửi status, một trạng thái thì gửi đúng trạng thái đó', () => {
    expect(toAdminComplaintListParams(parse('status=all')).status).toBeUndefined()
    expect(toAdminComplaintListParams(parse('status=BacBo')).status).toEqual(['BacBo'])
  })

  it('giá trị lạ thì coi như mặc định', () => {
    expect(parse('status=Sai&category=Sai&targetType=Sai&page=-2')).toEqual({
      status: undefined,
      category: undefined,
      targetType: undefined,
      page: 1,
    })
    expect(parse('page=99999999999').page).toBe(1)
  })

  it('đọc rồi ghi lại URL thì giữ nguyên bộ lọc', () => {
    const search = 'status=all&category=LuaDao&targetType=Room&page=3'
    expect(toAdminComplaintQuery(parse(search)).toString()).toBe(search)
    expect(toAdminComplaintQuery(parse('')).toString()).toBe('')
  })
})
