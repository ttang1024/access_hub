namespace AccessHub.Alarm.Application.Abstractions;

/// <summary>Pushes live updates to connected dashboards.</summary>
public interface IDashboardNotifier
{
    /// <summary>One push per batch: a full upload is one message through the backplane, not hundreds.</summary>
    Task SiteEventsAsync(IReadOnlyList<SiteEventDto> siteEvents, CancellationToken cancellationToken);

    Task AlarmChangedAsync(AlarmDto alarm, CancellationToken cancellationToken);
}
