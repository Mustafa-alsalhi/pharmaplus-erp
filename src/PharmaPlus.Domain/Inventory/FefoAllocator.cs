using PharmaPlus.Domain.Common;

namespace PharmaPlus.Domain.Inventory;

public sealed record FefoAllocation(
    Guid BatchId,
    string BatchNumber,
    DateOnly ExpiryDate,
    decimal AllocatedQuantity,
    decimal UnitCost);

/// <summary>
/// Pure domain engine enforcing strict FEFO (First-Expired, First-Out) batch allocation rules:
/// 1. Earliest valid expiry date first.
/// 2. Never allocate expired stock.
/// 3. Exclude quarantined, damaged, and depleted batches.
/// 4. Allocate across multiple batches when required.
/// </summary>
public static class FefoAllocator
{
    public static Result<IReadOnlyList<FefoAllocation>> Allocate(
        IEnumerable<Batch> candidateBatches,
        decimal requestedQuantity,
        DateOnly asOfDate)
    {
        if (requestedQuantity <= 0)
            return Result.Failure<IReadOnlyList<FefoAllocation>>("INV_INVALID_QTY", "Requested quantity must be positive.");

        var eligible = candidateBatches
            .Where(b => b.IsEligibleForFefo(asOfDate))
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.CreatedAtUtc)
            .ToList();

        var totalAvailable = eligible.Sum(b => b.UnreservedAvailable);
        if (totalAvailable < requestedQuantity)
        {
            return Result.Failure<IReadOnlyList<FefoAllocation>>(
                "INV_INSUFFICIENT_STOCK",
                $"Insufficient valid non-expired stock. Requested={requestedQuantity}, Available={totalAvailable}.");
        }

        var remaining = requestedQuantity;
        var allocations = new List<FefoAllocation>();

        foreach (var batch in eligible)
        {
            if (remaining <= 0) break;

            var take = Math.Min(remaining, batch.UnreservedAvailable);
            if (take <= 0) continue;

            allocations.Add(new FefoAllocation(
                batch.Id,
                batch.BatchNumber,
                batch.ExpiryDate,
                take,
                batch.UnitCost));

            remaining -= take;
        }

        return Result.Success<IReadOnlyList<FefoAllocation>>(allocations);
    }
}

