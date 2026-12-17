using AccessHub.AccessControl.Application.Abstractions;
using AccessHub.AccessControl.Domain.AccessLists;
using AccessHub.AccessControl.Domain.ReadModel;

namespace AccessHub.AccessControl.Application.Projection;

/// <summary>
/// Recomputes what each affected site should hold for each entity and appends a change only where the result differs
/// from what the site holds. This makes projections idempotent by construction: a redelivered or stale event produces
/// the same desired entries and therefore no changes.
/// It works on sets, with a fixed number of queries however many cards are affected, because projections run one at a
/// time: a slow one delays every revocation queued behind it.
/// </summary>
public sealed class SiteListReconciler(IProjectionStore store)
{
    /// <summary>Reconciles cards at the candidate sites and wherever they are held now.</summary>
    public async Task ReconcileCardsAsync(IReadOnlyCollection<CardState> cards, IReadOnlyCollection<Guid> candidateSites, DateTimeOffset changedAt, CancellationToken cancellationToken)
    {
        await store.SaveChangesAsync(cancellationToken);
        var holders = await store.GetCardholdersAsync(cards.Select(c => c.CardholderId).Distinct().ToList(), cancellationToken);
        var groups = await store.GetGroupsAsync(holders.Values.SelectMany(h => h.AccessGroupIds).Distinct().ToList(), cancellationToken);
        var cardsById = cards.ToDictionary(c => c.CardId);

        await ReconcileAsync(
            AccessListEntryKind.Card,
            cardsById.Keys,
            candidateSites,
            (cardId, siteId) => SiteEntryCalculator.ForCard(cardsById[cardId], holders.GetValueOrDefault(cardsById[cardId].CardholderId), groups, siteId),
            changedAt,
            cancellationToken);
    }

    /// <summary>Reconciles entities of one kind, given the entry each site should hold (null for none).</summary>
    public async Task ReconcileAsync(
        AccessListEntryKind kind, IReadOnlyCollection<Guid> entityIds, IReadOnlyCollection<Guid> candidateSites, Func<Guid, Guid, object?> desiredEntry, DateTimeOffset changedAt, CancellationToken cancellationToken)
    {
        await store.SaveChangesAsync(cancellationToken);
        var current = await store.GetEntriesAsync(kind, entityIds, cancellationToken);

        // Deterministic order (site, entity) so sequences are reproducible and site rows are locked in a stable order.
        var changes = entityIds.SelectMany(entity => candidateSites.Select(site => (SiteId: site, EntityId: entity)))
            .Union(current.Keys)
            .Order()
            .Select(key => new SiteEntryChange(key.SiteId, key.EntityId, EntryPayloads.Serialize(desiredEntry(key.EntityId, key.SiteId))))
            .Where(change => !string.Equals(change.Payload, current.GetValueOrDefault((change.SiteId, change.EntityId)), StringComparison.Ordinal))
            .ToList();

        if (changes.Count > 0)
        {
            await store.AppendChangesAsync(kind, changes, changedAt, cancellationToken);
        }
    }
}
