using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Organizations;

public enum DeviceType
{
    PosTerminal = 1,
    ManagerWorkstation = 2,
    LocalBranchServer = 3,
    MobileScanner = 4
}

/// <summary>
/// Represents a registered POS terminal, workstation, or local branch server for security & offline sync.
/// </summary>
public sealed class Device : BranchEntity
{
    private Device() { } // EF Core

    public Device(
        Guid tenantId,
        Guid branchId,
        string deviceIdentifier,
        string name,
        DeviceType deviceType)
    {
        SetTenant(tenantId);
        SetBranch(branchId);
        DeviceIdentifier = deviceIdentifier.Trim();
        Name = name.Trim();
        DeviceType = deviceType;
        IsTrusted = false;
        IsActive = true;
    }

    public string DeviceIdentifier { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public DeviceType DeviceType { get; private set; }
    public bool IsTrusted { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset? LastSyncAtUtc { get; private set; }

    public Branch Branch { get; private set; } = null!;

    public void MarkTrusted() => IsTrusted = true;
    public void RevokeTrust() => IsTrusted = false;
    public void RecordSync(DateTimeOffset syncedAtUtc) => LastSyncAtUtc = syncedAtUtc;
}

