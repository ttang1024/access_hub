using AccessHub.AccessControl.Application.Abstractions;
using AccessHub.AccessControl.Domain.AccessLists;
using AccessHub.AccessControl.Domain.ReadModel;
using AccessHub.BuildingBlocks.Application;
using AccessHub.BuildingBlocks.Domain;
using AccessHub.Contracts.IntegrationEvents.Cardholder;

namespace AccessHub.AccessControl.Application.Projection;

/// <summary>
/// A group change can move the group in or out of site lists and, with it, the cards of every member,
/// so the group and all members' cards are reconciled at every site the group touches now or touched before.
/// </summary>
public sealed class ApplyAccessGroupChangedHandler(IProjectionStore store, SiteListReconciler reconciler) : ICommandHandler<AccessGroupChanged>
{
    public async Task<Result> HandleAsync(AccessGroupChanged e, CancellationToken cancellationToken)
    {
        await store.AcquireProjectionLockAsync(cancellationToken);
        var group = await store.FindGroupAsync(e.AccessGroupId, cancellationToken);
        if (group is null)
        {
            group = AccessGroupState.Create(e.AccessGroupId);
            store.Add(group);
        }

        var sites = group.SiteIds.ToHashSet();
        var doors = e.Doors
            .Select(d => new GroupDoorState(d.DoorId, d.SiteId, d.Schedule.Select(w => new ScheduleWindow(w.Day, w.StartMinute, w.EndMinute)).ToList()))
            .ToList();
        if (!group.Apply(e.Name, e.IsDeleted, doors, e.Version))
        {
            return Result.Success();
        }

        sites.UnionWith(group.SiteIds);
        await reconciler.ReconcileAsync(
            AccessListEntryKind.AccessGroup, [group.AccessGroupId], sites, (_, siteId) => SiteEntryCalculator.ForGroup(group, siteId), e.OccurredAt, cancellationToken);

        var members = await store.GetCardholderIdsInGroupAsync(group.AccessGroupId, cancellationToken);
        var cards = await store.GetCardsOfCardholdersAsync(members, cancellationToken);
        await reconciler.ReconcileCardsAsync(cards, sites, e.OccurredAt, cancellationToken);
        return Result.Success();
    }
}
