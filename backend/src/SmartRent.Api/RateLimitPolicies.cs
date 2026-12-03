namespace SmartRent.Api;

/// <summary>
/// Tên các policy rate limiting. Ngưỡng cụ thể xem docs/security-design.md mục 6.
/// Gắn vào endpoint bằng thuộc tính [EnableRateLimiting(RateLimitPolicies.X)].
/// Nhóm đăng nhập không nằm ở đây vì chỉ đếm lần SAI — xem LoginAttemptLimiter.
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>
    /// Đăng ký tài khoản — 10 lần mỗi giờ theo IP;
    /// ngưỡng đặt ở cấu hình RateLimiting:RegisterPerHour.
    /// </summary>
    public const string Register = "register";

    /// <summary>
    /// Quên mật khẩu, đặt lại mật khẩu — mỗi endpoint 3 lần mỗi giờ theo IP;
    /// ngưỡng đặt ở cấu hình RateLimiting:AuthAccountPerHour.
    /// </summary>
    public const string AuthAccount = "auth-account";

    /// <summary>
    /// Gửi yêu cầu thuê, báo đã thanh toán, nộp hồ sơ Chủ trọ, đổi mật khẩu, tạo giao dịch qua cổng thanh toán, chọn kết
    /// quả trên cổng giả lập — 10 lần mỗi giờ.
    /// </summary>
    public const string BusinessWrite = "business-write";

    /// <summary>
    /// Tải file — 100 lần mỗi giờ theo tài khoản;
    /// ngưỡng đặt ở cấu hình RateLimiting:FileUploadPerHour.
    /// </summary>
    public const string FileUpload = "file-upload";

    /// <summary>Tìm kiếm và xem chi tiết phòng công khai — mỗi endpoint 60 lần mỗi phút theo IP.</summary>
    public const string PublicSearch = "public-search";

    /// <summary>
    /// Endpoint gọi AI: tìm kiếm tự nhiên, trợ lý, giải thích điểm ở ghép —
    /// mỗi endpoint 20 lần mỗi giờ theo tài khoản (FR-122).
    /// </summary>
    public const string Ai = "ai";

    /// <summary>Nhận kết quả từ cổng thanh toán (<c>POST /payments/ipn</c>) — 60 lần mỗi phút theo IP.</summary>
    public const string PaymentIpn = "payment-ipn";
}
