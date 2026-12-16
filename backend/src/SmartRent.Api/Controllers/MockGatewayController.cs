using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartRent.Api.Contracts;
using SmartRent.Api.Services;
using SmartRent.Infrastructure.Identity;

namespace SmartRent.Api.Controllers;

/// <summary>
/// Trang cổng thanh toán giả lập (T11) — api-design mục 9.2. Chỉ người thuê đã tạo giao dịch; cổng tắt thì mọi endpoint
/// ở đây trả 404.
/// </summary>
[ApiController]
[Route("api/v1/mock-gateway/sessions")]
[Authorize(Roles = AppRoles.Tenant)]
[RequirePaymentGateway]
public class MockGatewayController : ControllerBase
{
    private readonly PaymentService _service;

    public MockGatewayController(PaymentService service)
    {
        _service = service;
    }

    /// <summary>Số tiền, mô tả khoản và trạng thái để trang cổng hiển thị; giao dịch đã kết thúc vẫn trả về.</summary>
    [HttpGet("{code}")]
    public async Task<IActionResult> Get(string code, CancellationToken cancellationToken)
    {
        var result = await _service.GetMockSessionAsync(this.CurrentUserId(), code, cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }

    /// <summary>
    /// Người thuê chọn Thành công, Thất bại hoặc Hủy; cổng ký kết quả rồi xử lý như <c>POST /payments/ipn</c>. Trả trạng
    /// thái sau khi xử lý — chọn Thành công vẫn có thể ra Thất bại khi khoản đó không còn chờ trả.
    /// </summary>
    [HttpPost("{code}/complete")]
    [EnableRateLimiting(RateLimitPolicies.BusinessWrite)]
    public async Task<IActionResult> Complete(
        string code,
        CompleteMockGatewayRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CompleteMockSessionAsync(
            this.CurrentUserId(), code, request.Result!.Value, cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }
}
