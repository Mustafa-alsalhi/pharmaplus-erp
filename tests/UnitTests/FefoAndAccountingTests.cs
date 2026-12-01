using PharmaPlus.Domain.Accounting;
using PharmaPlus.Domain.CashManagement;
using PharmaPlus.Domain.Inventory;

namespace PharmaPlus.UnitTests;

public sealed class FefoAndAccountingTests
{
    [Fact]
    public void FefoAllocator_SelectsEarliestValidExpiry_SkipsExpiredAndQuarantined_AndSplitsAcrossBatches()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var whId = Guid.NewGuid();
        var medId = Guid.NewGuid();
        var today = new DateOnly(2026, 11, 30);

        var expiredBatch = new Batch(tenantId, branchId, whId, medId, "B-EXP", today.AddDays(-1), 50, 5m, 10m);
        var quarantinedBatch = new Batch(tenantId, branchId, whId, medId, "B-QUAR", today.AddDays(10), 50, 5m, 10m);
        quarantinedBatch.Quarantine();

        var batchLater = new Batch(tenantId, branchId, whId, medId, "B-LATE", today.AddDays(120), 20, 6m, 10m);
        var batchSooner = new Batch(tenantId, branchId, whId, medId, "B-SOON", today.AddDays(30), 8, 5.5m, 10m);

        var result = FefoAllocator.Allocate([expiredBatch, quarantinedBatch, batchLater, batchSooner], 15, today);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);
        Assert.Equal("B-SOON", result.Value[0].BatchNumber);
        Assert.Equal(8m, result.Value[0].AllocatedQuantity);
        Assert.Equal("B-LATE", result.Value[1].BatchNumber);
        Assert.Equal(7m, result.Value[1].AllocatedQuantity);
    }

    [Fact]
    public void FefoAllocator_Fails_WhenValidNonExpiredStockIsInsufficient()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var whId = Guid.NewGuid();
        var medId = Guid.NewGuid();
        var today = new DateOnly(2026, 11, 30);

        var expired = new Batch(tenantId, branchId, whId, medId, "B-EXP", today, 100, 5m, 10m);
        var valid = new Batch(tenantId, branchId, whId, medId, "B-OK", today.AddDays(60), 5, 5m, 10m);

        var result = FefoAllocator.Allocate([expired, valid], 10, today);

        Assert.True(result.IsFailure);
        Assert.Equal("INV_INSUFFICIENT_STOCK", result.ErrorCode);
    }

    [Fact]
    public void JournalEntry_RejectsUnbalancedPosting_AndSupportsImmutableReversal()
    {
        var tenantId = Guid.NewGuid();
        var cashAcc = Guid.NewGuid();
        var revAcc = Guid.NewGuid();
        var today = new DateOnly(2026, 11, 30);

        var entry = new JournalEntry(tenantId, null, "JE-001", today, "Test sale", "Sales");
        entry.AddLine(cashAcc, 100m, 0m);
        entry.AddLine(revAcc, 0m, 90m);

        var failPost = entry.Post(Guid.NewGuid(), DateTimeOffset.UtcNow);
        Assert.True(failPost.IsFailure);
        Assert.Equal("ACC_UNBALANCED", failPost.ErrorCode);

        entry.AddLine(revAcc, 0m, 10m);
        var okPost = entry.Post(Guid.NewGuid(), DateTimeOffset.UtcNow);
        Assert.True(okPost.IsSuccess);

        Assert.Throws<InvalidOperationException>(() => entry.AddLine(cashAcc, 5m, 0m));

        var reversal = entry.CreateReversal("JE-001-REV", today, "Correction");
        Assert.Equal(JournalEntryStatus.Reversed, entry.Status);
        Assert.True(reversal.IsBalanced);
        Assert.Equal(100m, reversal.TotalDebits);
        Assert.Equal(100m, reversal.TotalCredits);
    }

    [Fact]
    public void CashShift_CalculatesDifference_AndBlocksChangesAfterClose()
    {
        var shift = new CashShift(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m);
        shift.ApplyCashMovement(250m);
        shift.Close(345m, "Short 5");

        Assert.Equal(350m, shift.ExpectedBalance);
        Assert.Equal(-5m, shift.CashDifference);
        Assert.Equal(ShiftStatus.Closed, shift.Status);

        Assert.Throws<InvalidOperationException>(() => shift.ApplyCashMovement(10m));
    }
}

