using Microsoft.AspNetCore.Identity;

namespace PharmaPlus.Infrastructure.Identity;

public sealed class ApplicationRole : IdentityRole<Guid>
{
    public Guid? TenantId { get; set; }
    public string DisplayNameEn { get; set; } = string.Empty;
    public string DisplayNameAr { get; set; } = string.Empty;
    public bool IsSystemRole { get; set; }

    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}

