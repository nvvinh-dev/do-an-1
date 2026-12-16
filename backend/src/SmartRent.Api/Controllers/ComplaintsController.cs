using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartRent.Api.Contracts;
using SmartRent.Api.Services;
using SmartRent.Domain.Enums;
using SmartRent.Infrastructure.Identity;

namespace SmartRent.Api.Controllers;

/// <summary>
/// Khiếu nại phía người gửi — BP-13, api-design mục 19. Chỉ Người thuê và Chủ trọ; Admin gọi nhận 403. Quyền với đối
/// tượng và với khiếu nại do ComplaintService kiểm tra.
/// </summary>
[ApiController]
[Route("api/v1/complaints")]
[Authorize(Roles = $"{AppRoles.Tenant},{AppRoles.Landlord}")]
public class ComplaintsController : ControllerBase
{
    /// <summary>Trần của page để (page - 1) * pageSize không tràn số int.</summary>
    private const int MaxPage = 1_000_000;

    private readonly ComplaintService _service;

    public ComplaintsController(ComplaintService service)
    {
        _service = service;
    }

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.BusinessWrite)]
    public async Task<IActionResult> Submit(SubmitComplaintRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.SubmitAsync(
            this.CurrentUserId(), User.IsInRole(AppRoles.Landlord), request, cancellationToken);

        return result.Succeeded
            ? Created($"/api/v1/complaints/{result.Value!.Id}", result.Value)
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }

    /// <summary>Khiếu nại người gọi đã gửi, mới gửi trước; <c>status</c> lặp lại được để lấy nhiều trạng thái.</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] ComplaintStatus[]? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.ListAsync(
            this.CurrentUserId(),
            status ?? [],
            Math.Clamp(page, 1, MaxPage),
            Math.Clamp(pageSize, 1, 100),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Detail(long id, CancellationToken cancellationToken)
    {
        var result = await _service.GetDetailAsync(this.CurrentUserId(), id, cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }

    /// <summary>Bổ sung thông tin: Chờ bổ sung → Đang xem xét, trong 168 giờ kể từ lần Admin yêu cầu.</summary>
    [HttpPost("{id:long}/supplement")]
    [EnableRateLimiting(RateLimitPolicies.BusinessWrite)]
    public async Task<IActionResult> Supplement(
        long id,
        SupplementComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.SupplementAsync(this.CurrentUserId(), id, request, cancellationToken);

        return result.Succeeded
            ? NoContent()
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }
}
