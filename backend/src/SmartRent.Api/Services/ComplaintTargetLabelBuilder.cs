using Microsoft.EntityFrameworkCore;
using SmartRent.Domain.Enums;
using SmartRent.Infrastructure.Persistence;

namespace SmartRent.Api.Services;

/// <summary>
/// Ghép <c>targetLabel</c> của khiếu nại (api-design mục 19) — dùng chung cho danh sách và chi tiết của người gửi và
/// của Admin. Nhãn chỉ gồm loại, mã bản ghi, mã phòng và tên khu trọ, không dẫn thêm dữ liệu nào của bản ghi; hồ sơ ở
/// ghép chỉ ghi "Hồ sơ ở ghép" để không lộ thông tin của chủ hồ sơ.
/// </summary>
public class ComplaintTargetLabelBuilder
{
    private const string RoommateProfileLabel = "Hồ sơ ở ghép";

    private readonly AppDbContext _db;

    public ComplaintTargetLabelBuilder(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Mỗi cặp (loại, id) một nhãn; bản ghi không còn thì nhãn chỉ có loại và id.</summary>
    public async Task<IReadOnlyDictionary<(ComplaintTargetType Type, long Id), string>> BuildAsync(
        IEnumerable<(ComplaintTargetType Type, long Id)> targets,
        CancellationToken cancellationToken = default)
    {
        var distinct = targets.Distinct().ToList();

        List<long> IdsOf(ComplaintTargetType type) => distinct.Where(t => t.Type == type).Select(t => t.Id).ToList();

        var roomIds = IdsOf(ComplaintTargetType.Room);
        var contractIds = IdsOf(ComplaintTargetType.Contract);
        var invoiceIds = IdsOf(ComplaintTargetType.Invoice);
        var maintenanceIds = IdsOf(ComplaintTargetType.MaintenanceRequest);

        var rooms = roomIds.Count == 0
            ? []
            : await _db.Rooms.AsNoTracking()
                .Where(r => roomIds.Contains(r.Id))
                .Select(r => new RoomOf(r.Id, r.Code, r.Property.Name))
                .ToListAsync(cancellationToken);

        var contracts = contractIds.Count == 0
            ? []
            : await _db.Contracts.AsNoTracking()
                .Where(c => contractIds.Contains(c.Id))
                .Select(c => new RoomOf(c.Id, c.Room.Code, c.Room.Property.Name))
                .ToListAsync(cancellationToken);

        var invoices = invoiceIds.Count == 0
            ? []
            : await _db.Invoices.AsNoTracking()
                .Where(i => invoiceIds.Contains(i.Id))
                .Select(i => new RoomOf(i.Id, i.Contract.Room.Code, i.Contract.Room.Property.Name))
                .ToListAsync(cancellationToken);

        var maintenanceRequests = maintenanceIds.Count == 0
            ? []
            : await _db.MaintenanceRequests.AsNoTracking()
                .Where(m => maintenanceIds.Contains(m.Id))
                .Select(m => new RoomOf(m.Id, m.Contract.Room.Code, m.Contract.Room.Property.Name))
                .ToListAsync(cancellationToken);

        var found = new Dictionary<(ComplaintTargetType, long), RoomOf>();

        void Add(ComplaintTargetType type, IEnumerable<RoomOf> rows)
        {
            foreach (var row in rows)
            {
                found[(type, row.Id)] = row;
            }
        }

        Add(ComplaintTargetType.Room, rooms);
        Add(ComplaintTargetType.Contract, contracts);
        Add(ComplaintTargetType.Invoice, invoices);
        Add(ComplaintTargetType.MaintenanceRequest, maintenanceRequests);

        return distinct.ToDictionary(t => t, t => Label(t.Type, t.Id, found.GetValueOrDefault(t)));
    }

    private static string Label(ComplaintTargetType type, long id, RoomOf? room)
    {
        if (type == ComplaintTargetType.RoommateProfile)
        {
            return RoommateProfileLabel;
        }

        var roomPart = room is null ? null : $"Phòng {room.RoomCode} · {room.PropertyName}";

        return type switch
        {
            ComplaintTargetType.Room => roomPart ?? $"Phòng #{id}",
            ComplaintTargetType.Contract => WithRoom($"Hợp đồng #{id}", roomPart),
            ComplaintTargetType.Invoice => WithRoom($"Hóa đơn #{id}", roomPart),
            ComplaintTargetType.MaintenanceRequest => WithRoom($"Sự cố #{id}", roomPart),
            _ => $"#{id}"
        };
    }

    private static string WithRoom(string head, string? roomPart)
        => roomPart is null ? head : $"{head} · {roomPart}";

    /// <summary>Bản ghi kèm mã phòng và tên khu trọ của nó.</summary>
    private sealed record RoomOf(long Id, string RoomCode, string PropertyName);
}
