import type { ComplaintCategory, ComplaintResolutionAction, ComplaintTargetType } from '@/types/complaintTypes'

export const COMPLAINT_CATEGORY_LABELS: Record<ComplaintCategory, string> = {
  TinGiaMao: 'Tin đăng giả mạo',
  LuaDao: 'Lừa đảo',
  ViPhamThoaThuan: 'Vi phạm thỏa thuận',
  KhauTruThanhLy: 'Khấu trừ thanh lý',
  QuayRoi: 'Quấy rối',
  Khac: 'Khác',
}

export const COMPLAINT_TARGET_TYPE_LABELS: Record<ComplaintTargetType, string> = {
  Room: 'Phòng',
  Contract: 'Hợp đồng',
  Invoice: 'Hóa đơn',
  MaintenanceRequest: 'Sự cố',
  RoommateProfile: 'Hồ sơ ở ghép',
}

export const COMPLAINT_ACTION_LABELS: Record<ComplaintResolutionAction, string> = {
  CanhCao: 'Cảnh cáo',
  AnTin: 'Ẩn tin',
  GoAnTin: 'Gỡ ẩn tin',
  AnMoiTin: 'Ẩn mọi tin của Chủ trọ',
  GoAnMoiTin: 'Gỡ ẩn mọi tin của Chủ trọ',
  KhoaTaiKhoan: 'Khóa tài khoản',
  ThuHoiVaiTroChuTro: 'Thu hồi vai trò Chủ trọ',
}
