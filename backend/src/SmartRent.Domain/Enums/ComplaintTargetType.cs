namespace SmartRent.Domain.Enums;

/// <summary>Loại bản ghi mà khiếu nại liên kết tới (database-design mục 12.1).</summary>
public enum ComplaintTargetType
{
    Room,
    Contract,
    Invoice,
    MaintenanceRequest,
    RoommateProfile
}
