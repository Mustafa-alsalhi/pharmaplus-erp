using PharmaPlus.Domain.Common;
using PharmaPlus.Domain.Organizations;

namespace PharmaPlus.UnitTests;

public sealed class TenantEntityTests
{
    [Fact]
    public void Tenant_Creation_NormalizesCodesAndDefaultsActive()
    {
        var tenant = new Tenant("pharma-01", "Al Shifa Pharmacy", "صيدلية الشفاء", "yer", "ye");

        Assert.Equal("PHARMA-01", tenant.Code);
        Assert.Equal("YER", tenant.DefaultCurrencyCode);
        Assert.Equal("YE", tenant.CountryCode);
        Assert.True(tenant.IsActive);
        Assert.False(tenant.IsDeleted);
    }

    [Fact]
    public void Branch_SetTenant_ThrowsWhenEmpty()
    {
        Assert.Throws<ArgumentException>(() =>
            new Branch(Guid.Empty, "BR01", "Main Branch", "الفرع الرئيسي", true));
    }

    [Fact]
    public void Result_SuccessAndFailure_BehaveAsExpected()
    {
        var ok = Result.Success(42);
        var fail = Result.Failure<int>("ERR_TEST", "Failure message");

        Assert.True(ok.IsSuccess);
        Assert.Equal(42, ok.Value);

        Assert.True(fail.IsFailure);
        Assert.Equal("ERR_TEST", fail.ErrorCode);
        Assert.Throws<InvalidOperationException>(() => _ = fail.Value);
    }
}

