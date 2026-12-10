import { describe, expect, it } from 'vitest'
import { parseAdminComplaintFilters, toAdminComplaintListParams, toAdminComplaintQuery } from '@/utils/complaintListParams'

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
