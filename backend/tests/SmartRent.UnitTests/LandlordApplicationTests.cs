using SmartRent.Domain.Entities;
using SmartRent.Domain.Enums;

namespace SmartRent.UnitTests;

/// <summary>FR-168: thu hồi vai trò Chủ trọ chuyển hồ sơ Đã duyệt sang Đã thu hồi.</summary>
public class LandlordApplicationTests
{
    [Fact]
    public void Revoke_DaDuyet_DaThuHoi()
    {
        var application = new LandlordApplication { Status = LandlordApplicationStatus.DaDuyet };

        application.Revoke();

        Assert.Equal(LandlordApplicationStatus.DaThuHoi, application.Status);
    }

    [Theory]
    [InlineData(LandlordApplicationStatus.ChoDuyet)]
    [InlineData(LandlordApplicationStatus.TuChoi)]
    [InlineData(LandlordApplicationStatus.DaThuHoi)]
    public void Revoke_TrangThaiKhac_NemLoiVaGiuNguyen(LandlordApplicationStatus status)
    {
        var application = new LandlordApplication { Status = status };

        Assert.Throws<InvalidOperationException>(application.Revoke);
        Assert.Equal(status, application.Status);
    }
}
