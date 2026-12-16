using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;
using SmartRent.Infrastructure.Identity;

namespace SmartRent.Infrastructure.Persistence;

/// <summary>
/// DbContext của hệ thống. Quy ước đặt tên snake_case được cấu hình ở
/// <see cref="DependencyInjection.AddInfrastructure"/> thông qua UseSnakeCaseNamingConvention,
/// nên phần dưới đây chỉ khai báo kiểu dữ liệu, ràng buộc, quan hệ và chỉ mục.
/// </summary>
public class AppDbContext : IdentityDbContext<AppUser, AppRole, long>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<LandlordApplication> LandlordApplications => Set<LandlordApplication>();
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomServiceFee> RoomServiceFees => Set<RoomServiceFee>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<PropertyAmenity> PropertyAmenities => Set<PropertyAmenity>();
    public DbSet<RoomAmenity> RoomAmenities => Set<RoomAmenity>();
    public DbSet<PropertyImage> PropertyImages => Set<PropertyImage>();
    public DbSet<RoomImage> RoomImages => Set<RoomImage>();
    public DbSet<RentalRequest> RentalRequests => Set<RentalRequest>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<ContractServiceFee> ContractServiceFees => Set<ContractServiceFee>();
    public DbSet<ContractOccupant> ContractOccupants => Set<ContractOccupant>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<PaymentReport> PaymentReports => Set<PaymentReport>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RoommateProfile> RoommateProfiles => Set<RoommateProfile>();
    public DbSet<RoommateInvitation> RoommateInvitations => Set<RoommateInvitation>();
    public DbSet<RoommateBlock> RoommateBlocks => Set<RoommateBlock>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<MaintenanceRequestImage> MaintenanceRequestImages => Set<MaintenanceRequestImage>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<ComplaintSupplement> ComplaintSupplements => Set<ComplaintSupplement>();
    public DbSet<ComplaintImage> ComplaintImages => Set<ComplaintImage>();

    /// <summary>Số tiền: numeric(14,2).</summary>
    private const string Money = "numeric(14,2)";

    /// <summary>Chỉ số điện nước: numeric(12,2).</summary>
    private const string MeterIndex = "numeric(12,2)";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureIdentity(builder);
        ConfigureLandlordApplications(builder);
        ConfigureProperties(builder);
        ConfigureRooms(builder);
        ConfigureAmenities(builder);
        ConfigureImages(builder);
        ConfigureRentalRequests(builder);
        ConfigureContracts(builder);
        ConfigureInvoices(builder);
        ConfigureNotificationsAndAuditLogs(builder);
        ConfigureRoommates(builder);
        ConfigureMaintenanceRequests(builder);
        ConfigureComplaints(builder);
    }

    // ------------------------------------------------------------- Identity

    private static void ConfigureIdentity(ModelBuilder builder)
    {
        builder.Entity<AppUser>(entity =>
        {
            entity.ToTable("users", t => t.HasCheckConstraint(
                "ck_users_bank_account",
                "(bank_bin IS NULL AND bank_account_number IS NULL AND bank_account_name IS NULL) OR " +
                "(bank_bin IS NOT NULL AND bank_account_number IS NOT NULL AND bank_account_name IS NOT NULL)"));

            entity.Property(u => u.FullName).IsRequired();
        });

        builder.Entity<AppRole>(entity => entity.ToTable("roles"));

        // Identity đặt sẵn tên PascalCase cho các bảng phụ nên quy ước snake_case
        // không tự áp dụng được — phải đổi tên tường minh.
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserRole<long>>()
               .ToTable("user_roles");

        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserClaim<long>>()
               .ToTable("user_claims");

        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<long>>()
               .ToTable("user_logins");

        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<long>>()
               .ToTable("user_tokens");

        builder.Entity<Microsoft.AspNetCore.Identity.IdentityRoleClaim<long>>()
               .ToTable("role_claims");
    }

    // ---------------------------------------------------- Hồ sơ Chủ trọ

    private static void ConfigureLandlordApplications(ModelBuilder builder)
    {
        builder.Entity<LandlordApplication>(entity =>
        {
            entity.Property(a => a.IdCardNumber).IsRequired();
            entity.Property(a => a.IdCardFrontUrl).IsRequired();
            entity.Property(a => a.IdCardBackUrl).IsRequired();
            entity.Property(a => a.OwnershipDocumentUrl).IsRequired();
            entity.Property(a => a.Status).HasConversion<string>().IsRequired();

            entity.ToTable(t => t.HasCheckConstraint(
                "ck_landlord_applications_status",
                $"status IN ({EnumValues<LandlordApplicationStatus>()})"));

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(a => a.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(a => a.ReviewedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(a => new { a.UserId, a.Status });

            // FR-07: mỗi người chỉ có tối đa một hồ sơ chờ duyệt — chặn cả hai lượt nộp gửi cùng lúc.
            entity.HasIndex(a => a.UserId)
                  .IsUnique()
                  .HasFilter("status = 'ChoDuyet'")
                  .HasDatabaseName("ux_landlord_applications_user_cho_duyet");
        });
    }

    // -------------------------------------------------------------- Khu trọ

    private static void ConfigureProperties(ModelBuilder builder)
    {
        builder.Entity<Property>(entity =>
        {
            entity.Property(p => p.Name).IsRequired();
            entity.Property(p => p.Address).IsRequired();
            entity.Property(p => p.Ward).IsRequired();
            entity.Property(p => p.City).IsRequired();
            entity.Property(p => p.Status).HasConversion<string>().IsRequired();

            entity.ToTable(t => t.HasCheckConstraint(
                "ck_properties_status",
                $"status IN ({EnumValues<PropertyStatus>()})"));

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(p => p.LandlordUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Phân quyền theo sở hữu
            entity.HasIndex(p => p.LandlordUserId);

            // Bộ lọc khu vực
            entity.HasIndex(p => new { p.City, p.Ward });
        });
    }

    // --------------------------------------------------------------- Phòng

    private static void ConfigureRooms(ModelBuilder builder)
    {
        builder.Entity<Room>(entity =>
        {
            entity.Property(r => r.Code).IsRequired();
            entity.Property(r => r.Area).HasColumnType("numeric(8,2)");
            entity.Property(r => r.RentPrice).HasColumnType(Money);
            entity.Property(r => r.ElectricityUnitPrice).HasColumnType(Money);
            entity.Property(r => r.WaterUnitPrice).HasColumnType(Money);
            entity.Property(r => r.OccupancyStatus).HasConversion<string>().IsRequired();
            entity.Property(r => r.VisibilityStatus).HasConversion<string>().IsRequired();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_rooms_occupancy_status",
                    $"occupancy_status IN ({EnumValues<RoomOccupancyStatus>()})");

                t.HasCheckConstraint(
                    "ck_rooms_visibility_status",
                    $"visibility_status IN ({EnumValues<RoomVisibilityStatus>()})");
            });

            entity.HasOne(r => r.Property)
                  .WithMany(p => p.Rooms)
                  .HasForeignKey(r => r.PropertyId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Mã phòng duy nhất trong một khu trọ
            entity.HasIndex(r => new { r.PropertyId, r.Code }).IsUnique();

            // Điều kiện hiển thị trong kết quả tìm kiếm
            entity.HasIndex(r => new { r.OccupancyStatus, r.VisibilityStatus });

            // Bộ lọc tìm kiếm
            entity.HasIndex(r => r.RentPrice);
            entity.HasIndex(r => r.Area);
            entity.HasIndex(r => r.MaxOccupants);
        });

        builder.Entity<RoomServiceFee>(entity =>
        {
            entity.Property(f => f.Name).IsRequired();
            entity.Property(f => f.Amount).HasColumnType(Money);

            entity.HasOne(f => f.Room)
                  .WithMany(r => r.ServiceFees)
                  .HasForeignKey(f => f.RoomId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }

    // ------------------------------------------------------------ Tiện ích

    private static void ConfigureAmenities(ModelBuilder builder)
    {
        builder.Entity<Amenity>(entity =>
        {
            entity.Property(a => a.Name).IsRequired();
            entity.Property(a => a.Scope).HasConversion<string>().IsRequired();

            entity.ToTable(t => t.HasCheckConstraint(
                "ck_amenities_scope",
                $"scope IN ({EnumValues<AmenityScope>()})"));

            entity.HasIndex(a => a.Name).IsUnique();
        });

        builder.Entity<PropertyAmenity>(entity =>
        {
            entity.HasKey(pa => new { pa.PropertyId, pa.AmenityId });

            entity.HasOne(pa => pa.Property)
                  .WithMany(p => p.Amenities)
                  .HasForeignKey(pa => pa.PropertyId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(pa => pa.Amenity)
                  .WithMany()
                  .HasForeignKey(pa => pa.AmenityId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RoomAmenity>(entity =>
        {
            entity.HasKey(ra => new { ra.RoomId, ra.AmenityId });

            entity.HasOne(ra => ra.Room)
                  .WithMany(r => r.Amenities)
                  .HasForeignKey(ra => ra.RoomId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ra => ra.Amenity)
                  .WithMany()
                  .HasForeignKey(ra => ra.AmenityId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // ---------------------------------------------------------------- Ảnh

    private static void ConfigureImages(ModelBuilder builder)
    {
        builder.Entity<PropertyImage>(entity =>
        {
            entity.Property(i => i.Url).IsRequired();

            entity.HasOne(i => i.Property)
                  .WithMany(p => p.Images)
                  .HasForeignKey(i => i.PropertyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RoomImage>(entity =>
        {
            entity.Property(i => i.Url).IsRequired();

            entity.HasOne(i => i.Room)
                  .WithMany(r => r.Images)
                  .HasForeignKey(i => i.RoomId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }

    // ------------------------------------------------------- Yêu cầu thuê

    private static void ConfigureRentalRequests(ModelBuilder builder)
    {
        builder.Entity<RentalRequest>(entity =>
        {
            entity.Property(r => r.Status).HasConversion<string>().IsRequired();

            entity.ToTable(t => t.HasCheckConstraint(
                "ck_rental_requests_status",
                $"status IN ({EnumValues<RentalRequestStatus>()})"));

            entity.HasOne(r => r.Room)
                  .WithMany()
                  .HasForeignKey(r => r.RoomId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(r => r.TenantUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Tìm các yêu cầu cùng phòng đang chờ duyệt để tự từ chối
            entity.HasIndex(r => new { r.RoomId, r.Status });

            entity.HasIndex(r => r.TenantUserId);

            // BR-27: mỗi người thuê chỉ có một yêu cầu chờ duyệt cho mỗi phòng — chặn cả hai lượt gửi cùng lúc.
            entity.HasIndex(r => new { r.RoomId, r.TenantUserId }, "ux_rental_requests_room_tenant_cho_duyet")
                  .IsUnique()
                  .HasFilter("status = 'ChoDuyet'")
                  .HasDatabaseName("ux_rental_requests_room_tenant_cho_duyet");

            // BR-28: mỗi người thuê chỉ giữ một phòng — chặn hai lượt duyệt gửi gần như đồng thời.
            // Đặt tên riêng để cùng tồn tại với chỉ mục thường trên tenant_user_id ở trên.
            entity.HasIndex(r => r.TenantUserId, "ux_rental_requests_tenant_da_duyet")
                  .IsUnique()
                  .HasFilter("status = 'DaDuyet'")
                  .HasDatabaseName("ux_rental_requests_tenant_da_duyet");

            ConfigureRowVersion(entity);
        });
    }

    // ----------------------------------------------------------- Hợp đồng

    private static void ConfigureContracts(ModelBuilder builder)
    {
        builder.Entity<Contract>(entity =>
        {
            entity.Property(c => c.RentPrice).HasColumnType(Money);
            entity.Property(c => c.ElectricityUnitPrice).HasColumnType(Money);
            entity.Property(c => c.WaterUnitPrice).HasColumnType(Money);
            entity.Property(c => c.DepositAmount).HasColumnType(Money);
            entity.Property(c => c.DepositRefundedAmount).HasColumnType(Money);
            entity.Property(c => c.InitialElectricityIndex).HasColumnType(MeterIndex);
            entity.Property(c => c.InitialWaterIndex).HasColumnType(MeterIndex);
            entity.Property(c => c.Status).HasConversion<string>().IsRequired();
            entity.Property(c => c.DepositReceivedMethod).HasConversion<string>();
            entity.Property(c => c.DepositRefundMethod).HasConversion<string>();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_contracts_status",
                    $"status IN ({EnumValues<ContractStatus>()})");

                t.HasCheckConstraint(
                    "ck_contracts_deposit_received_method",
                    $"deposit_received_method IN ({EnumValues<PaymentMethod>()})");

                t.HasCheckConstraint(
                    "ck_contracts_deposit_refund_method",
                    $"deposit_refund_method IN ({EnumValues<PaymentMethod>()})");
            });

            entity.HasOne(c => c.Room)
                  .WithMany()
                  .HasForeignKey(c => c.RoomId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(c => c.TenantUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.RentalRequest)
                  .WithMany()
                  .HasForeignKey(c => c.RentalRequestId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(c => c.CancelledByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(c => c.MoveOutNoticeByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            ConfigureRowVersion(entity);

            // Một phòng chỉ có tối đa một hợp đồng đang chiếm dụng tại một thời điểm
            entity.HasIndex(c => c.RoomId)
                  .IsUnique()
                  .HasFilter("status IN ('DangHieuLuc', 'SapHetHan', 'DangThanhLy')")
                  .HasDatabaseName("ux_contracts_room_dang_chiem_dung");

            entity.HasIndex(c => c.TenantUserId);
        });

        builder.Entity<ContractServiceFee>(entity =>
        {
            entity.Property(f => f.Name).IsRequired();
            entity.Property(f => f.Amount).HasColumnType(Money);

            entity.HasOne(f => f.Contract)
                  .WithMany(c => c.ServiceFees)
                  .HasForeignKey(f => f.ContractId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ContractOccupant>(entity =>
        {
            entity.Property(o => o.FullName).IsRequired();

            entity.HasOne(o => o.Contract)
                  .WithMany(c => c.Occupants)
                  .HasForeignKey(o => o.ContractId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }

    // ------------------------------------------------------------ Hóa đơn

    private static void ConfigureInvoices(ModelBuilder builder)
    {
        builder.Entity<Invoice>(entity =>
        {
            entity.Property(i => i.Type).HasConversion<string>().IsRequired();
            entity.Property(i => i.Status).HasConversion<string>().IsRequired();

            entity.Property(i => i.PreviousElectricityIndex).HasColumnType(MeterIndex);
            entity.Property(i => i.CurrentElectricityIndex).HasColumnType(MeterIndex);
            entity.Property(i => i.PreviousWaterIndex).HasColumnType(MeterIndex);
            entity.Property(i => i.CurrentWaterIndex).HasColumnType(MeterIndex);

            entity.Property(i => i.ElectricityUnitPrice).HasColumnType(Money);
            entity.Property(i => i.ElectricityAmount).HasColumnType(Money);
            entity.Property(i => i.WaterUnitPrice).HasColumnType(Money);
            entity.Property(i => i.WaterAmount).HasColumnType(Money);
            entity.Property(i => i.RentAmount).HasColumnType(Money);
            entity.Property(i => i.ServiceFeeAmount).HasColumnType(Money);
            entity.Property(i => i.TotalAmount).HasColumnType(Money);
            entity.Property(i => i.PaidAmount).HasColumnType(Money);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_invoices_type",
                    $"type IN ({EnumValues<InvoiceType>()})");

                t.HasCheckConstraint(
                    "ck_invoices_status",
                    $"status IN ({EnumValues<InvoiceStatus>()})");

                // Chỉ số mới không được nhỏ hơn chỉ số cũ
                t.HasCheckConstraint(
                    "ck_invoices_chi_so_dien",
                    "current_electricity_index >= previous_electricity_index");

                t.HasCheckConstraint(
                    "ck_invoices_chi_so_nuoc",
                    "current_water_index >= previous_water_index");
            });

            entity.HasOne(i => i.Contract)
                  .WithMany(c => c.Invoices)
                  .HasForeignKey(i => i.ContractId)
                  .OnDelete(DeleteBehavior.Restrict);

            // BR-17: mỗi hợp đồng chỉ có một hóa đơn định kỳ chưa hủy cho mỗi kỳ —
            // hóa đơn đã hủy không chặn việc lập lại kỳ đó.
            entity.HasIndex(i => new { i.ContractId, i.PeriodStart, i.PeriodEnd })
                  .IsUnique()
                  .HasFilter("type = 'DinhKy' AND status <> 'DaHuy'")
                  .HasDatabaseName("ux_invoices_contract_ky_dinh_ky");

            // FR-54: mỗi hợp đồng tối đa một hóa đơn thanh lý.
            // Đặt tên riêng để không trùng chỉ mục khóa ngoại trên contract_id.
            entity.HasIndex(i => i.ContractId, "ux_invoices_contract_thanh_ly")
                  .IsUnique()
                  .HasFilter("type = 'ThanhLy'")
                  .HasDatabaseName("ux_invoices_contract_thanh_ly");

            // Quét hóa đơn quá hạn
            entity.HasIndex(i => new { i.Status, i.DueDate });

            // Người thuê báo thanh toán đúng lúc Chủ trọ lập bảng thanh lý kết chuyển chính hóa đơn đó: một bên nhận
            // 409, hóa đơn không vừa Chờ xác nhận vừa Đã chuyển thanh lý.
            ConfigureRowVersion(entity);
        });

        builder.Entity<InvoiceLine>(entity =>
        {
            entity.Property(l => l.Category).HasConversion<string>().IsRequired();
            entity.Property(l => l.Description).IsRequired();
            entity.Property(l => l.Amount).HasColumnType(Money);

            entity.ToTable(t => t.HasCheckConstraint(
                "ck_invoice_lines_category",
                $"category IN ({EnumValues<InvoiceLineCategory>()})"));

            entity.HasOne(l => l.Invoice)
                  .WithMany(i => i.Lines)
                  .HasForeignKey(l => l.InvoiceId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(l => l.RelatedInvoice)
                  .WithMany()
                  .HasForeignKey(l => l.RelatedInvoiceId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PaymentReport>(entity =>
        {
            entity.Property(p => p.Source).HasConversion<string>().IsRequired();
            entity.Property(p => p.Status).HasConversion<string>().IsRequired();
            entity.Property(p => p.ReportedAmount).HasColumnType(Money);
            entity.Property(p => p.ConfirmedAmount).HasColumnType(Money);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_payment_reports_status",
                    $"status IN ({EnumValues<PaymentReportStatus>()})");

                t.HasCheckConstraint(
                    "ck_payment_reports_source",
                    $"source IN ({EnumValues<PaymentReportSource>()})");

                // database-design mục 6.3: lượt báo tay có minh chứng và không gắn giao dịch; lượt qua cổng gắn đúng
                // một giao dịch, không minh chứng, hệ thống ghi nhận ở DaXacNhan ngay (BR-29).
                t.HasCheckConstraint(
                    "ck_payment_reports_theo_nguon",
                    "(source = 'BaoTay' AND proof_image_url IS NOT NULL AND payment_transaction_id IS NULL)"
                    + " OR (source = 'CongThanhToan' AND payment_transaction_id IS NOT NULL AND proof_image_url IS NULL"
                    + " AND confirmed_by_user_id IS NULL AND status = 'DaXacNhan')");
            });

            // FR-153: một giao dịch qua cổng sinh tối đa một lượt thanh toán.
            entity.HasIndex(p => p.PaymentTransactionId).IsUnique();

            entity.HasOne(p => p.PaymentTransaction)
                  .WithMany()
                  .HasForeignKey(p => p.PaymentTransactionId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.Invoice)
                  .WithMany(i => i.PaymentReports)
                  .HasForeignKey(p => p.InvoiceId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(p => p.ConfirmedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PaymentTransaction>(entity =>
        {
            entity.Property(t => t.Code).IsRequired();
            entity.Property(t => t.Purpose).HasConversion<string>().IsRequired();
            entity.Property(t => t.Status).HasConversion<string>().IsRequired();
            entity.Property(t => t.Amount).HasColumnType(Money);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_payment_transactions_purpose",
                    $"purpose IN ({EnumValues<PaymentTransactionPurpose>()})");

                t.HasCheckConstraint(
                    "ck_payment_transactions_status",
                    $"status IN ({EnumValues<PaymentTransactionStatus>()})");

                t.HasCheckConstraint("ck_payment_transactions_amount", "amount > 0");

                // Đúng một trong hai khoản có giá trị, khớp với mục đích (database-design mục 6.4).
                t.HasCheckConstraint(
                    "ck_payment_transactions_khoan",
                    "(purpose = 'HoaDon' AND invoice_id IS NOT NULL AND contract_id IS NULL)"
                    + " OR (purpose = 'TienCoc' AND contract_id IS NOT NULL AND invoice_id IS NULL)");

                t.HasCheckConstraint(
                    "ck_payment_transactions_ly_do_that_bai",
                    "status <> 'ThatBai' OR failure_reason IS NOT NULL");
            });

            // Tra giao dịch theo mã trong URL và trong kết quả cổng gửi về.
            entity.HasIndex(t => t.Code).IsUnique();

            // FR-151: mỗi hóa đơn, mỗi khoản cọc tối đa một giao dịch đang chờ. Đặt tên riêng để không trùng chỉ mục
            // khóa ngoại trên cùng cột.
            entity.HasIndex(t => t.InvoiceId, "ux_payment_transactions_invoice_cho_thanh_toan")
                  .IsUnique()
                  .HasFilter("status = 'ChoThanhToan'")
                  .HasDatabaseName("ux_payment_transactions_invoice_cho_thanh_toan");

            entity.HasIndex(t => t.ContractId, "ux_payment_transactions_contract_cho_thanh_toan")
                  .IsUnique()
                  .HasFilter("status = 'ChoThanhToan'")
                  .HasDatabaseName("ux_payment_transactions_contract_cho_thanh_toan");

            entity.HasOne(t => t.Invoice)
                  .WithMany()
                  .HasForeignKey(t => t.InvoiceId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Contract)
                  .WithMany()
                  .HasForeignKey(t => t.ContractId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(t => t.PayerUserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // ------------------------------------------- Thông báo và nhật ký

    private static void ConfigureNotificationsAndAuditLogs(ModelBuilder builder)
    {
        builder.Entity<Notification>(entity =>
        {
            entity.Property(n => n.EventType).IsRequired();
            entity.Property(n => n.Title).IsRequired();
            entity.Property(n => n.Content).IsRequired();

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(n => n.RecipientUserId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Đếm thông báo chưa đọc
            entity.HasIndex(n => new { n.RecipientUserId, n.IsRead });
        });

        builder.Entity<AuditLog>(entity =>
        {
            entity.Property(a => a.Action).IsRequired();
            entity.Property(a => a.EntityType).IsRequired();
            entity.Property(a => a.OldValue).HasColumnType("jsonb");
            entity.Property(a => a.NewValue).HasColumnType("jsonb");

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(a => a.ActorUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Tra cứu khi xử lý khiếu nại
            entity.HasIndex(a => new { a.EntityType, a.EntityId });
        });
    }

    // ---------------------------------------------- Ở ghép (BP-11, Phase 2)

    private static void ConfigureRoommates(ModelBuilder builder)
    {
        builder.Entity<RoommateProfile>(entity =>
        {
            entity.Property(p => p.Gender).HasConversion<string>().IsRequired();
            entity.Property(p => p.PreferredRoommateGender).HasConversion<string>().IsRequired();
            entity.Property(p => p.City).IsRequired();
            entity.Property(p => p.BudgetMin).HasColumnType(Money);
            entity.Property(p => p.BudgetMax).HasColumnType(Money);
            entity.Property(p => p.SleepTime).HasConversion<string>().IsRequired();
            entity.Property(p => p.Cooking).HasConversion<string>().IsRequired();
            entity.Property(p => p.NoiseLevel).HasConversion<string>().IsRequired();
            entity.Property(p => p.OccupationType).HasConversion<string>().IsRequired();
            entity.Property(p => p.OrganizationName).IsRequired();
            entity.Property(p => p.Visibility).HasConversion<string>().IsRequired();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_roommate_profiles_gender",
                    $"gender IN ({EnumValues<Gender>()})");

                t.HasCheckConstraint(
                    "ck_roommate_profiles_preferred_roommate_gender",
                    $"preferred_roommate_gender IN ({EnumValues<PreferredRoommateGender>()})");

                t.HasCheckConstraint(
                    "ck_roommate_profiles_sleep_time",
                    $"sleep_time IN ({EnumValues<SleepTime>()})");

                t.HasCheckConstraint(
                    "ck_roommate_profiles_cooking",
                    $"cooking IN ({EnumValues<CookingFrequency>()})");

                t.HasCheckConstraint(
                    "ck_roommate_profiles_noise_level",
                    $"noise_level IN ({EnumValues<NoiseLevel>()})");

                t.HasCheckConstraint(
                    "ck_roommate_profiles_occupation_type",
                    $"occupation_type IN ({EnumValues<OccupationType>()})");

                // FR-112: chỉ sinh viên có mã trường trong danh mục.
                t.HasCheckConstraint(
                    "ck_roommate_profiles_school_code",
                    $"school_code IS NULL OR occupation_type = '{nameof(OccupationType.SinhVien)}'");

                t.HasCheckConstraint(
                    "ck_roommate_profiles_visibility",
                    $"visibility IN ({EnumValues<RoommateProfileVisibility>()})");

                t.HasCheckConstraint("ck_roommate_profiles_budget_min", "budget_min > 0");

                t.HasCheckConstraint("ck_roommate_profiles_budget_max", "budget_max >= budget_min");
            });

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(p => p.TenantUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Mỗi Người thuê một hồ sơ
            entity.HasIndex(p => p.TenantUserId).IsUnique();
        });

        builder.Entity<RoommateInvitation>(entity =>
        {
            entity.Property(i => i.Status).HasConversion<string>().IsRequired();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_roommate_invitations_status",
                    $"status IN ({EnumValues<RoommateInvitationStatus>()})");

                t.HasCheckConstraint(
                    "ck_roommate_invitations_khac_nguoi",
                    "recipient_user_id <> sender_user_id");
            });

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(i => i.SenderUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(i => i.RecipientUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // FR-116: chặn hai lời mời đang chờ cùng chiều khi gửi đồng thời; chiều ngược lại do service kiểm tra.
            entity.HasIndex(i => new { i.SenderUserId, i.RecipientUserId })
                  .IsUnique()
                  .HasFilter("status = 'ChoPhanHoi'")
                  .HasDatabaseName("ux_roommate_invitations_sender_recipient_cho_phan_hoi");
        });

        builder.Entity<RoommateBlock>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint(
                "ck_roommate_blocks_khac_nguoi",
                "blocked_user_id <> blocker_user_id"));

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(b => b.BlockerUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(b => b.BlockedUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(b => new { b.BlockerUserId, b.BlockedUserId }).IsUnique();
        });
    }

    // --------------------------------------------- Sự cố (BP-08, Phase 2)

    private static void ConfigureMaintenanceRequests(ModelBuilder builder)
    {
        builder.Entity<MaintenanceRequest>(entity =>
        {
            entity.Property(m => m.Title).IsRequired();
            entity.Property(m => m.Description).IsRequired();
            entity.Property(m => m.Urgency).HasConversion<string>().IsRequired();
            entity.Property(m => m.Status).HasConversion<string>().IsRequired();
            entity.Property(m => m.EstimatedCompensation).HasColumnType(Money);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_maintenance_requests_urgency",
                    $"urgency IN ({EnumValues<MaintenanceUrgency>()})");

                t.HasCheckConstraint(
                    "ck_maintenance_requests_status",
                    $"status IN ({EnumValues<MaintenanceRequestStatus>()})");

                t.HasCheckConstraint(
                    "ck_maintenance_requests_estimated_compensation",
                    "estimated_compensation > 0");
            });

            entity.HasOne(m => m.Contract)
                  .WithMany()
                  .HasForeignKey(m => m.ContractId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Liệt kê sự cố theo hợp đồng; truy quyền sở hữu
            entity.HasIndex(m => m.ContractId);

            // Quét sự cố Mới quá 72 giờ chưa tiếp nhận
            entity.HasIndex(m => new { m.Status, m.CreatedAt });

            // Quét sự cố Chờ người thuê xác nhận quá hạn tự đóng
            entity.HasIndex(m => new { m.Status, m.CompletedAt });

            // Hai bên có thể thao tác cùng lúc trên một sự cố: bên lưu sau nhận 409.
            ConfigureRowVersion(entity);
        });

        builder.Entity<MaintenanceRequestImage>(entity =>
        {
            entity.Property(i => i.Url).IsRequired();

            entity.HasOne(i => i.MaintenanceRequest)
                  .WithMany(m => m.Images)
                  .HasForeignKey(i => i.MaintenanceRequestId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }

    // ------------------------------------------- Khiếu nại (BP-13, Phase 2)

    private static void ConfigureComplaints(ModelBuilder builder)
    {
        builder.Entity<Complaint>(entity =>
        {
            entity.Property(c => c.TargetType).HasConversion<string>().IsRequired();
            entity.Property(c => c.Category).HasConversion<string>().IsRequired();
            entity.Property(c => c.Status).HasConversion<string>().IsRequired();
            entity.Property(c => c.Description).IsRequired();

            // text[]: mỗi phần tử là tên biện pháp.
            entity.PrimitiveCollection(c => c.ResolutionActions)
                  .ElementType(e => e.HasConversion<string>());

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_complaints_target_type",
                    $"target_type IN ({EnumValues<ComplaintTargetType>()})");

                t.HasCheckConstraint(
                    "ck_complaints_category",
                    $"category IN ({EnumValues<ComplaintCategory>()})");

                t.HasCheckConstraint(
                    "ck_complaints_status",
                    $"status IN ({EnumValues<ComplaintStatus>()})");

                // Ít nhất một biện pháp, mỗi phần tử thuộc danh mục; chỉ có khi DaXuLy (database-design mục 12.1).
                t.HasCheckConstraint(
                    "ck_complaints_resolution_actions",
                    "resolution_actions IS NULL OR (cardinality(resolution_actions) >= 1"
                    + $" AND resolution_actions <@ ARRAY[{EnumValues<ComplaintResolutionAction>()}]::text[])");

                t.HasCheckConstraint(
                    "ck_complaints_resolution_actions_da_xu_ly",
                    "(status = 'DaXuLy') = (resolution_actions IS NOT NULL)");

                t.HasCheckConstraint(
                    "ck_complaints_resolution_note",
                    "status NOT IN ('DaXuLy', 'BacBo') OR resolution_note IS NOT NULL");
            });

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(c => c.ComplainantUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(c => c.AccusedUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(c => c.AcceptedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(c => c.ResolvedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // FR-158: một khiếu nại đang mở mỗi đối tượng mỗi người; lớp chặn cuối khi hai request tới cùng lúc.
            entity.HasIndex(c => new { c.ComplainantUserId, c.TargetType, c.TargetId })
                  .IsUnique()
                  .HasFilter("status IN ('ChoXuLy', 'DangXemXet', 'ChoBoSung')")
                  .HasDatabaseName("ux_complaints_complainant_target_dang_mo");

            // Người gửi xem khiếu nại của mình. Khai báo tường minh vì EF coi chỉ mục unique có điều kiện ở trên
            // đã phủ khóa ngoại và không tự tạo, trong khi chỉ mục đó chỉ chứa khiếu nại đang mở.
            entity.HasIndex(c => c.ComplainantUserId);

            // Danh sách của Admin, đếm trên dashboard
            entity.HasIndex(c => new { c.Status, c.CreatedAt });

            // Admin và người gửi có thể thao tác cùng lúc (bổ sung đúng lúc bác bỏ): bên lưu sau nhận 409.
            ConfigureRowVersion(entity);
        });

        builder.Entity<ComplaintSupplement>(entity =>
        {
            entity.Property(s => s.RequestNote).IsRequired();

            entity.HasOne(s => s.Complaint)
                  .WithMany(c => c.Supplements)
                  .HasForeignKey(s => s.ComplaintId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<AppUser>()
                  .WithMany()
                  .HasForeignKey(s => s.RequestedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Mỗi khiếu nại tối đa một lần yêu cầu đang chờ. Đặt tên riêng để khai báo được thêm chỉ mục thường
            // trên cùng cột ngay dưới.
            entity.HasIndex(s => s.ComplaintId, "ux_complaint_supplements_complaint_dang_cho")
                  .IsUnique()
                  .HasFilter("responded_at IS NULL")
                  .HasDatabaseName("ux_complaint_supplements_complaint_dang_cho");

            // Liệt kê các lần theo khiếu nại; quét lần chờ quá 168 giờ
            entity.HasIndex(s => s.ComplaintId);
        });

        builder.Entity<ComplaintImage>(entity =>
        {
            entity.Property(i => i.Url).IsRequired();

            entity.HasOne(i => i.Complaint)
                  .WithMany(c => c.Images)
                  .HasForeignKey(i => i.ComplaintId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(i => i.ComplaintSupplement)
                  .WithMany(s => s.Images)
                  .HasForeignKey(i => i.ComplaintSupplementId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }

    /// <summary>
    /// Dùng cột hệ thống xmin của PostgreSQL làm concurrency token: hai thao tác cùng đổi trạng thái
    /// một bản ghi (duyệt và rút một yêu cầu thuê, thu hồi và xác nhận một hợp đồng...) không ghi đè nhau —
    /// bên lưu sau nhận DbUpdateConcurrencyException. xmin có sẵn trên mọi bảng nên không sinh cột mới.
    /// </summary>
    private static void ConfigureRowVersion<TEntity>(EntityTypeBuilder<TEntity> entity) where TEntity : class
        => entity.Property<uint>("RowVersion")
                 .HasColumnName("xmin")
                 .HasColumnType("xid")
                 .IsRowVersion();

    /// <summary>
    /// Sinh danh sách giá trị hợp lệ của một enum để dùng trong ràng buộc CHECK.
    /// Thêm hoặc bớt giá trị trong enum sẽ tự sinh migration cập nhật ràng buộc.
    /// </summary>
    private static string EnumValues<TEnum>() where TEnum : struct, Enum
        => string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"));
}
