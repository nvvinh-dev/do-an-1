using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartRent.Api.Contracts;
using SmartRent.Api.Services;
using SmartRent.Domain;
using SmartRent.Infrastructure.Identity;

namespace SmartRent.Api.Controllers;

/// <summary>
/// Giao dịch qua cổng thanh toán giả lập — BR-29, api-design mục 9.2. Chỉ Người thuê tạo và xem giao dịch; Admin và Chủ
/// trọ nhận 403. <c>POST /payments/ipn</c> là nơi cổng gửi kết quả về: không dùng token mà xác thực bằng chữ ký HMAC.
/// </summary>
[ApiController]
[Route("api/v1/payments")]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService _service;

    public PaymentsController(PaymentService service)
    {
        _service = service;
    }

    /// <summary>
    /// Tạo giao dịch cho một hóa đơn hoặc tiền cọc của một hợp đồng; số tiền do server tính. Trả 201 kèm
    /// <c>paymentUrl</c> của trang cổng.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Tenant)]
    [EnableRateLimiting(RateLimitPolicies.BusinessWrite)]
    public async Task<IActionResult> Create(CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateAsync(this.CurrentUserId(), request, cancellationToken);

        return result.Succeeded
            ? Created($"/api/v1/payments/{result.Value!.Code}", result.Value)
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }

    /// <summary>Trạng thái giao dịch cho trang kết quả; quá hạn mà còn chờ thì chuyển Hết hạn trước khi trả.</summary>
    [HttpGet("{code}")]
    [Authorize(Roles = AppRoles.Tenant)]
    public async Task<IActionResult> Get(string code, CancellationToken cancellationToken)
    {
        var result = await _service.GetAsync(this.CurrentUserId(), code, cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }

    /// <summary>
    /// Nhận kết quả từ cổng. Chữ ký sai trả 400 và không đổi gì; kết quả sai nghiệp vụ vẫn trả 200 với trạng thái sau khi
    /// xử lý; gửi lại kết quả đã xử lý trả trạng thái hiện có.
    /// </summary>
    [HttpPost("ipn")]
    [AllowAnonymous]
    [RequirePaymentGateway]
    [EnableRateLimiting(RateLimitPolicies.PaymentIpn)]
    public async Task<IActionResult> Ipn(PaymentIpnRequest request, CancellationToken cancellationToken)
    {
        var message = new PaymentGatewayMessage(
            request.Code!,
            request.GatewayTransactionNo!,
            request.Amount!.Value,
            request.Result!,
            request.PaidAt!,
            request.Signature!);

        var result = await _service.ProcessGatewayResultAsync(
            message, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }
}
