using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Infrastructure.Identity;

namespace PharmaPlus.UnitTests;

public sealed class JwtTokenServiceTests
{
    private static JwtTokenService CreateService()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "PharmaPlus.Test",
            Audience = "PharmaPlus.Client",
            SigningKey = "TEST-SIGNING-KEY-AT-LEAST-64-CHARACTERS-LONG-FOR-HMAC-SHA256-OK!",
            AccessTokenMinutes = 30,
            RefreshTokenDays = 14
        });
        return new JwtTokenService(options);
    }

    [Fact]
    public void GenerateAccessToken_IncludesTenantBranchRolesAndPermissions()
    {
        var service = CreateService();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "pharmacist@alshifa.local",
            TenantId = tenantId,
            DefaultBranchId = branchId,
            PreferredLanguage = "ar"
        };

        var (token, expiresAt) = service.GenerateAccessToken(
            user,
            [SystemRoles.Pharmacist],
            [Permissions.SalesCreate, Permissions.MedicinesView]);

        Assert.True(expiresAt > DateTimeOffset.UtcNow);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(tenantId.ToString(), jwt.Claims.First(c => c.Type == "tenant_id").Value);
        Assert.Equal(branchId.ToString(), jwt.Claims.First(c => c.Type == "branch_id").Value);
        Assert.Contains(jwt.Claims, c => c.Type == "permission" && c.Value == Permissions.SalesCreate);
        Assert.Contains(jwt.Claims, c => c.Type == "permission" && c.Value == Permissions.MedicinesView);
    }

    [Fact]
    public void HashToken_IsDeterministicAndDiffersFromRawToken()
    {
        var service = CreateService();
        var raw = service.GenerateRefreshToken();
        var hash1 = service.HashToken(raw);
        var hash2 = service.HashToken(raw);

        Assert.NotEqual(raw, hash1);
        Assert.Equal(hash1, hash2);
        Assert.Equal(64, hash1.Length); // SHA-256 hex length
    }
}

