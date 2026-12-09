namespace SmartRent.Domain.Enums;

/// <summary>
/// Vòng đời khiếu nại (BP-13, tài liệu phân tích mục 8.9). ChoXuLy, DangXemXet, ChoBoSung là khiếu nại đang mở;
/// DaXuLy, BacBo, DaDong là trạng thái kết thúc.
/// </summary>
public enum ComplaintStatus
{
    ChoXuLy,
    DangXemXet,
    ChoBoSung,
    DaXuLy,
    BacBo,
    DaDong
}
