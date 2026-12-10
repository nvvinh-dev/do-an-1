using Microsoft.EntityFrameworkCore;
using SmartRent.Api.Contracts;
using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;
using SmartRent.Infrastructure.Persistence;

namespace SmartRent.Api.Services;

/// <summary>
/// Dựng nội dung bản ghi liên kết của khiếu nại cho Admin (BR-24, FR-164, api-design mục 19). Dùng lại chi tiết của
/// từng service dưới góc nhìn Chủ trọ sở hữu — góc nhìn này không có <c>paymentQr</c> (BR-26) — rồi bỏ <c>path</c> của
/// ảnh. Không kiểm tra trạng thái khiếu nại và không ghi nhật ký: bên gọi lo.
/// </summary>
public class ComplaintTargetBuilder
{
    private readonly AppDbContext _db;
    private readonly PropertyService _properties;
    private readonly ContractService _contracts;
    private readonly InvoiceService _invoices;
    private readonly MaintenanceRequestService _maintenanceRequests;

    public ComplaintTargetBuilder(
        AppDbContext db,
        PropertyService properties,
        ContractService contracts,
        InvoiceService invoices,
        MaintenanceRequestService maintenanceRequests)
    {
        _db = db;
        _properties = properties;
        _contracts = contracts;
        _invoices = invoices;
        _maintenanceRequests = maintenanceRequests;
    }

    public async Task<ComplaintTargetResponse> BuildAsync(
        Complaint complaint,
        CancellationToken cancellationToken = default)
    {
        var id = complaint.TargetId;
        var empty = new ComplaintTargetResponse(complaint.TargetType, id, null, null, null, null, null);

        switch (complaint.TargetType)
        {
            case ComplaintTargetType.Room:
            {
                var landlordUserId = await _db.Rooms
                    .Where(r => r.Id == id)
                    .Select(r => r.Property.LandlordUserId)
                    .SingleAsync(cancellationToken);

                return empty with { Room = await RoomAsync(landlordUserId, id, cancellationToken) };
            }

            case ComplaintTargetType.Contract:
                return empty with { Contract = await ContractAsync(id, cancellationToken) };

            case ComplaintTargetType.Invoice:
            {
                var contractId = await _db.Invoices
                    .Where(i => i.Id == id)
                    .Select(i => i.ContractId)
                    .SingleAsync(cancellationToken);

                return empty with
                {
                    Invoice = await InvoiceAsync(id, contractId, cancellationToken),
                    Contract = await ContractAsync(contractId, cancellationToken)
                };
            }

            case ComplaintTargetType.MaintenanceRequest:
            {
                var contractId = await _db.MaintenanceRequests
                    .Where(m => m.Id == id)
                    .Select(m => m.ContractId)
                    .SingleAsync(cancellationToken);

                var landlordUserId = await LandlordOfContractAsync(contractId, cancellationToken);

                return empty with
                {
                    MaintenanceRequest = ValueOf(
                        await _maintenanceRequests.GetDetailAsync(landlordUserId, id, cancellationToken)),
                    Contract = await ContractAsync(contractId, cancellationToken)
                };
            }

            case ComplaintTargetType.RoommateProfile:
            {
                // Chủ hồ sơ xóa được hồ sơ sau khi bị khiếu nại; khi đó trả null.
                var profile = await _db.RoommateProfiles
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

                return empty with
                {
                    RoommateProfile = profile is null ? null : RoommateProfileService.ToPublicResponse(profile)
                };
            }

            default:
                throw new InvalidOperationException($"Loại đối tượng khiếu nại chưa khai báo: {complaint.TargetType}.");
        }
    }

    private async Task<RoomResponse> RoomAsync(long landlordUserId, long roomId, CancellationToken cancellationToken)
    {
        var room = ValueOf(await _properties.GetRoomAsync(landlordUserId, roomId, cancellationToken));

        return room with { Images = room.Images.Select(i => i with { Path = null }).ToList() };
    }

    private async Task<ContractDetailResponse> ContractAsync(long contractId, CancellationToken cancellationToken)
    {
        var landlordUserId = await LandlordOfContractAsync(contractId, cancellationToken);

        return ValueOf(await _contracts.GetDetailAsync(landlordUserId, contractId, cancellationToken));
    }

    private async Task<InvoiceDetailResponse> InvoiceAsync(
        long invoiceId,
        long contractId,
        CancellationToken cancellationToken)
    {
        var landlordUserId = await LandlordOfContractAsync(contractId, cancellationToken);
        var invoice = ValueOf(await _invoices.GetDetailAsync(landlordUserId, invoiceId, cancellationToken));

        return invoice with
        {
            ElectricityMeterPhotoPath = null,
            WaterMeterPhotoPath = null,
            Lines = invoice.Lines.Select(l => l with { EvidencePath = null }).ToList()
        };
    }

    private Task<long> LandlordOfContractAsync(long contractId, CancellationToken cancellationToken)
        => _db.Contracts
            .Where(c => c.Id == contractId)
            .Select(c => c.Room.Property.LandlordUserId)
            .SingleAsync(cancellationToken);

    /// <summary>
    /// Gọi dưới danh nghĩa Chủ trọ sở hữu thì luôn đọc được; bản ghi liên kết không xóa được (trừ hồ sơ ở ghép), nên
    /// thất bại là lỗi lập trình.
    /// </summary>
    private static T ValueOf<T>(ServiceResult<T> result)
        => result.Succeeded
            ? result.Value!
            : throw new InvalidOperationException($"Không đọc được bản ghi liên kết của khiếu nại: {result.Error}");
}
