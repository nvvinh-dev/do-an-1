namespace SmartRent.Domain.Entities;

/// <summary>
/// Ảnh khiếu nại — đường dẫn file AnhKhieuNai trong bucket riêng tư. Ảnh gửi lúc tạo khiếu nại có
/// <see cref="ComplaintSupplementId"/> null; ảnh gửi kèm một lần bổ sung trỏ tới lần đó. Không sửa, không xóa.
/// </summary>
public class ComplaintImage
{
    public long Id { get; set; }

    public long ComplaintId { get; set; }

    public Complaint Complaint { get; set; } = null!;

    public long? ComplaintSupplementId { get; set; }

    public ComplaintSupplement? ComplaintSupplement { get; set; }

    public string Url { get; set; } = string.Empty;

    /// <summary>Thứ tự trong lần gửi, từ 0.</summary>
    public int DisplayOrder { get; set; }
}
