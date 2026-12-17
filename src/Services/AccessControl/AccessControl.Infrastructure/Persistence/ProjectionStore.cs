using AccessHub.AccessControl.Application.Abstractions;
using AccessHub.AccessControl.Domain.AccessLists;
using AccessHub.AccessControl.Domain.ReadModel;
using Microsoft.EntityFrameworkCore;

namespace AccessHub.AccessControl.Infrastructure.Persistence;

internal sealed class ProjectionStore(AccessControlDbContext db, TimeProvider clock) : IProjectionStore
{
    // Arbitrary constant key for the transaction-scoped advisory lock that serialises projections.
    private const long ProjectionLockKey = 0x4143_4345_5353; // "ACCESS"

    public async Task AcquireProjectionLockAsync(CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Projections must run inside a transaction (the consumer outbox provides one).");
        }

        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({ProjectionLockKey})", cancellationToken);
    }

    public async Task<SiteState?> FindSiteAsync(Guid siteId, CancellationToken cancellationToken) =>
        await db.Sites.FindAsync([siteId], cancellationToken);

    public async Task<DoorState?> FindDoorAsync(Guid doorId, CancellationToken cancellationToken) =>
        await db.Doors.FindAsync([doorId], cancellationToken);

    public async Task<AccessGroupState?> FindGroupAsync(Guid accessGroupId, CancellationToken cancellationToken) =>
        await db.AccessGroups.FindAsync([accessGroupId], cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, AccessGroupState>> GetGroupsAsync(IReadOnlyCollection<Guid> accessGroupIds, CancellationToken cancellationToken) =>
        await db.AccessGroups.AsNoTracking().Where(g => accessGroupIds.Contains(g.AccessGroupId)).ToDictionaryAsync(g => g.AccessGroupId, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, CardholderState>> GetCardholdersAsync(IReadOnlyCollection<Guid> cardholderIds, CancellationToken cancellationToken) =>
        await db.Cardholders.AsNoTracking().Where(c => cardholderIds.Contains(c.CardholderId)).ToDictionaryAsync(c => c.CardholderId, cancellationToken);

    public async Task<CardholderState?> FindCardholderAsync(Guid cardholderId, CancellationToken cancellationToken) =>
        await db.Cardholders.FindAsync([cardholderId], cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetCardholderIdsInGroupAsync(Guid accessGroupId, CancellationToken cancellationToken) =>
        await db.Database
            .SqlQuery<Guid>($"SELECT cardholder_id AS \"Value\" FROM access_control.cardholders WHERE access_group_ids @> ARRAY[{accessGroupId}]::uuid[]")
            .ToListAsync(cancellationToken);

    public async Task<CardState?> FindCardAsync(Guid cardId, CancellationToken cancellationToken) =>
        await db.Cards.FindAsync([cardId], cancellationToken);

    public async Task<IReadOnlyList<CardState>> GetCardsOfCardholdersAsync(IReadOnlyCollection<Guid> cardholderIds, CancellationToken cancellationToken) =>
        await db.Cards.AsNoTracking().Where(c => cardholderIds.Contains(c.CardholderId)).ToListAsync(cancellationToken);

    public void Add(SiteState site) => db.Sites.Add(site);

    public void Add(DoorState door) => db.Doors.Add(door);

    public void Add(AccessGroupState group) => db.AccessGroups.Add(group);

    public void Add(CardholderState cardholder) => db.Cardholders.Add(cardholder);

    public void Add(CardState card) => db.Cards.Add(card);

    public async Task<IReadOnlyDictionary<(Guid SiteId, Guid EntityId), string>> GetEntriesAsync(AccessListEntryKind kind, IReadOnlyCollection<Guid> entityIds, CancellationToken cancellationToken) =>
        await db.SiteEntries.AsNoTracking()
            .Where(e => e.Kind == kind && entityIds.Contains(e.EntityId))
            .ToDictionaryAsync(e => (e.SiteId, e.EntityId), e => e.Payload, cancellationToken);

    public async Task AppendChangesAsync(AccessListEntryKind kind, IReadOnlyCollection<SiteEntryChange> changes, DateTimeOffset changedAt, CancellationToken cancellationToken)
    {
        var siteIds = changes.Select(c => c.SiteId).Distinct().ToArray();
        var entityIds = changes.Select(c => c.EntityId).Distinct().ToArray();

        // A change can arrive before SiteRegistered; the site row is the sequence counter, so make sure it exists.
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO access_control.sites (site_id, name, time_zone_id, version, last_sequence, pruned_through_sequence)
            SELECT id, '', 'UTC', 0, 0, 0 FROM unnest({siteIds}::uuid[]) AS id ON CONFLICT (site_id) DO NOTHING
            """,
            cancellationToken);

        // The row locks are held until commit, so sequences for a site commit in the order they were allocated
        // and a reader can never see sequence N+1 before N.
        var sites = (await db.Sites
                .FromSql($"SELECT * FROM access_control.sites WHERE site_id = ANY({siteIds}) ORDER BY site_id FOR UPDATE")
                .ToListAsync(cancellationToken))
            .ToDictionary(s => s.SiteId);
        var entries = await db.SiteEntries
            .Where(e => e.Kind == kind && entityIds.Contains(e.EntityId) && siteIds.Contains(e.SiteId))
            .ToDictionaryAsync(e => (e.SiteId, e.EntityId), cancellationToken);
        var now = clock.GetUtcNow();

        foreach (var change in changes)
        {
            var entry = entries.GetValueOrDefault((change.SiteId, change.EntityId));
            if (change.Payload is null)
            {
                db.SiteEntries.Remove(entry!);
            }
            else if (entry is null)
            {
                db.SiteEntries.Add(new SiteEntry(change.SiteId, kind, change.EntityId, change.Payload));
            }
            else
            {
                entry.Payload = change.Payload;
            }

            db.SiteChanges.Add(new SiteChange(change.SiteId, sites[change.SiteId].AllocateSequence(), kind, change.EntityId, change.Payload, changedAt, now));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken) => await db.SaveChangesAsync(cancellationToken);
}
