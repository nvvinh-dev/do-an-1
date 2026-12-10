using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartRent.Api.Contracts;
using SmartRent.Api.Services;
using SmartRent.Domain.Enums;
using SmartRent.Infrastructure.Identity;

namespace SmartRent.Api.Controllers;

/// <summary>Xử lý khiếu nại — chỉ Admin; BP-13, api-design mục 19.</summary>
[ApiController]
[Route("api/v1/admin/complaints")]
[Authorize(Roles = AppRoles.Admin)]
public class AdminComplaintsController : ControllerBase
{
    /// <summary>Trần của page để (page - 1) * pageSize không tràn số int.</summary>
    private const int MaxPage = 1_000_000;

    private readonly ComplaintAdminService _service;

    public AdminComplaintsController(ComplaintAdminService service)
    {
        _service = service;
    }

    /// <summary>Mọi khiếu nại, mới gửi trước; <c>status</c> lặp lại được để lấy nhiều trạng thái.</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] ComplaintStatus[]? status,
        [FromQuery] ComplaintCategory? category,
        [FromQuery] ComplaintTargetType? targetType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.ListAsync(
            status ?? [],
            category,
            targetType,
            Math.Clamp(page, 1, MaxPage),
            Math.Clamp(pageSize, 1, 100),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Detail(long id, CancellationToken cancellationToken)
    {
        var result = await _service.GetDetailAsync(id, cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }

    /// <summary>Đọc bản ghi liên kết của khiếu nại đang mở (BR-24); mỗi lần đọc ghi một dòng nhật ký.</summary>
    [HttpGet("{id:long}/target")]
    public async Task<IActionResult> Target(long id, CancellationToken cancellationToken)
    {
        var result = await _service.GetTargetAsync(this.CurrentUserId(), id, cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : Problem(detail: result.Error, statusCode: result.StatusCode);
    }

    /// <summary>Tiếp nhận: Chờ xử lý → Đang xem xét.</summary>
    [HttpPost("{id:long}/accept")]
    public async Task<IActionResult> Accept(long id, CancellationToken cancellationToken)
        => ToActionResult(await _service.AcceptAsync(this.CurrentUserId(), id, cancellationToken));

    /// <summary>Yêu cầu người gửi bổ sung: Đang xem xét → Chờ bổ sung.</summary>
    [HttpPost("{id:long}/request-info")]
    public async Task<IActionResult> RequestInfo(
        long id,
        RequestComplaintInfoRequest request,
        CancellationToken cancellationToken)
        => ToActionResult(await _service.RequestInfoAsync(this.CurrentUserId(), id, request.Note, cancellationToken));

    /// <summary>Bác bỏ: Đang xem xét → Bác bỏ.</summary>
    [HttpPost("{id:long}/reject")]
    public async Task<IActionResult> Reject(
        long id,
        RejectComplaintRequest request,
        CancellationToken cancellationToken)
        => ToActionResult(await _service.RejectAsync(this.CurrentUserId(), id, request.Reason, cancellationToken));

    /// <summary>Xử lý kèm biện pháp: Đang xem xét → Đã xử lý.</summary>
    [HttpPost("{id:long}/resolve")]
    public async Task<IActionResult> Resolve(
        long id,
        ResolveComplaintRequest request,
        CancellationToken cancellationToken)
        => ToActionResult(await _service.ResolveAsync(
            this.CurrentUserId(), id, request.Note, request.Actions!, cancellationToken));

    private IActionResult ToActionResult(ServiceResult result)
        => result.Succeeded
            ? NoContent()
            : Problem(detail: result.Error, statusCode: result.StatusCode);
}
