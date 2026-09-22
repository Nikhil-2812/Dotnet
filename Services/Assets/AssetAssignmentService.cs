using team_6_dotnet.Models.Assets;

namespace team_6_dotnet.Services.Assets;

/// <summary>
/// Assign and return inventory assets using user IDs. Persistence is <see cref="IInventoryPersistence"/>.
/// </summary>
public sealed class AssetAssignmentService : IAssetAssignmentService
{
    private readonly IInventoryPersistence _persistence;
    private readonly IAssetLifecycleService _lifecycle;

    public AssetAssignmentService(IInventoryPersistence persistence, IAssetLifecycleService lifecycle)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(lifecycle);
        _persistence = persistence;
        _lifecycle = lifecycle;
    }

    public async Task AssignAsync(AssetAssignmentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.AssigneeUserId <= 0)
        {
            throw new ArgumentException("AssigneeUserId must be a positive user ID.", nameof(request));
        }

        if (request.AssignedByUserId <= 0)
        {
            throw new ArgumentException("AssignedByUserId must be a positive user ID.", nameof(request));
        }

        var asset = await _persistence.GetAssetByIdAsync(request.AssetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Asset {request.AssetId} was not found.");

        if (asset.Status is AssetStatus.Retired or AssetStatus.Lost)
        {
            throw new InvalidOperationException($"Asset {asset.Id} cannot be assigned because its status is {asset.Status}.");
        }

        if (asset.Status is AssetStatus.UnderMaintenance)
        {
            throw new InvalidOperationException($"Asset {asset.Id} cannot be assigned while UnderMaintenance.");
        }

        var open = await _persistence.GetOpenAssignmentForAssetAsync(asset.Id, cancellationToken).ConfigureAwait(false);
        if (open is not null)
        {
            throw new InvalidOperationException($"Asset {asset.Id} already has an open assignment ({open.Id}).");
        }

        var now = DateTime.UtcNow;
        if (request.DueAt is DateTime dueAt && dueAt < now)
        {
            throw new ArgumentException("DueAt cannot be before the assignment time.", nameof(request));
        }

        var fromStatus = asset.Status;
        var assignment = new AssetAssignment
        {
            AssetId = asset.Id,
            AssigneeUserId = request.AssigneeUserId,
            AssignedByUserId = request.AssignedByUserId,
            AssignedAt = now,
            DueAt = request.DueAt,
            Notes = InventoryRules.NormalizeOptional(request.Notes)
        };

        await _persistence.AddAssignmentAsync(assignment, cancellationToken).ConfigureAwait(false);

        asset.Status = AssetStatus.Assigned;
        asset.CurrentAssigneeUserId = request.AssigneeUserId;
        asset.QuantityOnHand = InventoryRules.CanonicalQuantity(asset.IsSerialized, asset.QuantityOnHand, asset.Status);
        asset.UpdatedAt = now;
        await _persistence.UpdateAssetAsync(asset, cancellationToken).ConfigureAwait(false);

        await _lifecycle.RecordEventAsync(
            new AssetLifecycleEventData
            {
                AssetId = asset.Id,
                FromStatus = fromStatus.ToString(),
                ToStatus = AssetStatus.Assigned.ToString(),
                Condition = asset.Condition.ToString(),
                ActorUserId = request.AssignedByUserId,
                OccurredAt = now,
                Reason = "Asset assigned."
            },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task ReturnAsync(int assetId, int? assignmentId, string? notes, CancellationToken cancellationToken = default)
    {
        var asset = await _persistence.GetAssetByIdAsync(assetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Asset {assetId} was not found.");

        var open = await _persistence.GetOpenAssignmentForAssetAsync(assetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Asset {assetId} has no open assignment to return.");

        if (assignmentId is int expectedId && open.Id != expectedId)
        {
            throw new InvalidOperationException($"Assignment {expectedId} is not the open assignment for asset {assetId}.");
        }

        var now = DateTime.UtcNow;
        open.ReturnedAt = now;
        var extraNotes = InventoryRules.NormalizeOptional(notes);
        if (extraNotes is not null)
        {
            open.Notes = string.IsNullOrWhiteSpace(open.Notes) ? extraNotes : $"{open.Notes} {extraNotes}";
        }

        await _persistence.UpdateAssignmentAsync(open, cancellationToken).ConfigureAwait(false);

        var fromStatus = asset.Status;
        asset.Status = AssetStatus.Available;
        asset.CurrentAssigneeUserId = null;
        asset.QuantityOnHand = InventoryRules.CanonicalQuantity(asset.IsSerialized, asset.QuantityOnHand, asset.Status);
        asset.UpdatedAt = now;
        await _persistence.UpdateAssetAsync(asset, cancellationToken).ConfigureAwait(false);

        await _lifecycle.RecordEventAsync(
            new AssetLifecycleEventData
            {
                AssetId = asset.Id,
                FromStatus = fromStatus.ToString(),
                ToStatus = AssetStatus.Available.ToString(),
                Condition = asset.Condition.ToString(),
                OccurredAt = now,
                Reason = "Asset returned."
            },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AssetAssignmentRecord>> GetAssignmentHistoryAsync(
        int assetId,
        CancellationToken cancellationToken = default)
    {
        var asset = await _persistence.GetAssetByIdAsync(assetId, cancellationToken).ConfigureAwait(false);
        if (asset is null)
        {
            throw new InvalidOperationException($"Asset {assetId} was not found.");
        }

        var assignments = await _persistence.GetAssignmentsForAssetAsync(assetId, cancellationToken).ConfigureAwait(false);
        return assignments
            .OrderBy(assignment => assignment.AssignedAt)
            .ThenBy(assignment => assignment.Id)
            .Select(assignment => new AssetAssignmentRecord
            {
                Id = assignment.Id,
                AssetId = assignment.AssetId,
                AssigneeUserId = assignment.AssigneeUserId,
                AssignedByUserId = assignment.AssignedByUserId,
                AssignedAt = assignment.AssignedAt,
                ReturnedAt = assignment.ReturnedAt,
                DueAt = assignment.DueAt,
                Notes = assignment.Notes
            })
            .ToList();
    }
}
