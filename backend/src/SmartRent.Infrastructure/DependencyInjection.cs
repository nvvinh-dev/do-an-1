using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartRent.Infrastructure.Ai;
using SmartRent.Infrastructure.Email;
using SmartRent.Infrastructure.Payments;
using SmartRent.Infrastructure.Persistence;
using SmartRent.Infrastructure.Storage;

namespace SmartRent.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Đăng ký tầng truy cập dữ liệu và các dịch vụ ngoài.
    /// Mọi secret KHÔNG nằm trong source code — xem docs/security-design.md mục 5.3.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Thieu ConnectionStrings:DefaultConnection. " +
                "Khi phat trien, dat bang: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\"");
        }

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString)
                   .UseSnakeCaseNamingConvention());

        services.AddScoped<AuditLogger>();
        services.AddScoped<Notifier>();

        services.Configure<SupabaseStorageOptions>(
            configuration.GetSection(SupabaseStorageOptions.SectionName));

        services.AddHttpClient<IFileStorage, SupabaseStorageClient>();

        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
        // Singleton: email được gửi nền sau khi request kết thúc, và SmtpEmailSender không giữ trạng thái.
        services.AddSingleton<IEmailSender, SmtpEmailSender>();

        // Cổng thanh toán giả lập (api-design mục 9.2): bật Mock mà thiếu khóa ký kết quả hoặc khóa ngắn hơn 32 ký tự thì
        // dừng ngay khi khởi động (security-design mục 9 điều 21), không chờ tới lần thanh toán đầu tiên mới báo lỗi.
        var paymentGatewaySection = configuration.GetSection(PaymentGatewayOptions.SectionName);
        var paymentGateway = paymentGatewaySection.Get<PaymentGatewayOptions>() ?? new PaymentGatewayOptions();

        if (paymentGateway.Mode == PaymentGatewayMode.Mock
            && paymentGateway.HashSecret.Length < PaymentGatewayOptions.MinHashSecretLength)
        {
            throw new InvalidOperationException(
                "PaymentGateway:Mode = Mock nhung thieu PaymentGateway:HashSecret hoac khoa ngan hon " +
                $"{PaymentGatewayOptions.MinHashSecretLength} ky tu. Khi phat trien, dat bang: " +
                "dotnet user-secrets set \"PaymentGateway:HashSecret\" \"...\"");
        }

        services.Configure<PaymentGatewayOptions>(paymentGatewaySection);
        services.AddSingleton<MockGateway>();

        // Thiếu Gemini:ApiKey thì vẫn đăng ký bình thường: ứng dụng khởi động, chỉ endpoint AI trả 503 (FR-121).
        var geminiSection = configuration.GetSection(GeminiOptions.SectionName);
        services.Configure<GeminiOptions>(geminiSection);

        if (geminiSection.GetValue<bool>(nameof(GeminiOptions.UseFake)))
        {
            services.AddSingleton<IAiClient, FakeAiClient>();
        }
        else
        {
            services.AddHttpClient<IAiClient, GeminiClient>(client =>
            {
                client.BaseAddress = new Uri(GeminiClient.BaseAddress);
                // GeminiClient tự hủy từng lần gọi (tối đa 10 giây); HttpClient.Timeout chỉ là chặn dự phòng.
                client.Timeout = GeminiClient.TotalTimeout;
            });
        }

        return services;
    }
}
