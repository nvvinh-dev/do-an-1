namespace SmartRent.Domain.Entities;

/// <summary>
/// Một lần Admin yêu cầu bổ sung và phần người gửi bổ sung (database-design mục 12.2). Mỗi khiếu nại có tối đa
/// một lần đang chờ (<see cref="RespondedAt"/> null); dòng không sửa sau khi đã có phần bổ sung.
/// </summary>
public class ComplaintSupplement
{
    public long Id { get; set; }

    public long ComplaintId { get; set; }

    public Complaint Complaint { get; set; } = null!;

    /// <summary>Nội dung Admin yêu cầu, 1–1000 ký tự.</summary>
    public string RequestNote { get; set; } = string.Empty;

    public long RequestedByUserId { get; set; }

    /// <summary>Mốc 168 giờ của lần này.</summary>
    public DateTimeOffset RequestedAt { get; set; }

    /// <summary>Phần người gửi bổ sung, 1–2000 ký tự; null khi chưa bổ sung.</summary>
    public string? ResponseText { get; set; }

    public DateTimeOffset? RespondedAt { get; set; }

    /// <summary>Từ 0 tới 5 ảnh gửi kèm lần bổ sung này.</summary>
    public ICollection<ComplaintImage> Images { get; set; } = [];

    public bool IsPending => RespondedAt is null;

    /// <summary>Hạn bổ sung: 168 giờ tính đủ giờ kể từ lần yêu cầu (kiến trúc mục 7.1).</summary>
    public DateTimeOffset Deadline => RequestedAt + Complaint.SupplementWindow;
}
