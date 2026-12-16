namespace SmartRent.Domain.Enums;

/// <summary>Biện pháp Admin áp dụng khi xử lý khiếu nại (api-design mục 19, FR-166 – FR-168).</summary>
public enum ComplaintResolutionAction
{
    CanhCao,
    AnTin,
    GoAnTin,
    AnMoiTin,
    GoAnMoiTin,
    KhoaTaiKhoan,
    ThuHoiVaiTroChuTro
}
