using AccessHub.AccessControl.Application.Abstractions;
using AccessHub.BuildingBlocks.Domain;
using Microsoft.Extensions.Options;

namespace AccessHub.AccessControl.Application.Sync;

/// <summary>
/// Serves <c>StreamChanges</c>: sends every change after the client's sequence, in order and with no gaps, then keeps
/// sending new ones as they commit, with a heartbeat when idle. Every change is read from the log; the in-process feed
/// only says when to look. It subscribes <em>before</em> reading the backlog, so a change committed in between is either
/// in the backlog or announced afterwards.
/// </summary>
public sealed class SiteChangeStreamer(
    ISiteChangeLog changeLog,
    ISiteChangeFeed feed,
    ISyncStatusTracker status,
    AccessControlMetrics metrics,
    IOptions<SyncOptions> options,
    TimeProvider clock)
{
    private readonly SyncOptions _options = options.Value;

    public async Task<Result> StreamAsync(Guid siteId, long fromSequence, Func<SiteStreamItem, CancellationToken, Task> write, CancellationToken cancellationToken)
    {
        var position = await changeLog.GetPositionAsync(siteId, cancellationToken);
        if (position is null)
        {
            return SyncErrors.UnknownSite(siteId);
        }

        if (fromSequence < position.PrunedThroughSequence || fromSequence > position.LastSequence)
        {
            return SyncErrors.SequenceUnavailable(fromSequence, position.PrunedThroughSequence, position.LastSequence);
        }

        using var subscription = feed.Subscribe(siteId);
        metrics.StreamOpened(siteId);
        try
        {
            await status.StreamOpenedAsync(siteId, cancellationToken);

            // Asking for changes after N proves the site holds N (for example, straight after a snapshot).
            await status.DeliveredAsync(siteId, fromSequence, cancellationToken);
            var lastSent = fromSequence;
            var latest = position.LastSequence;
            var nextHeartbeat = clock.GetUtcNow() + _options.HeartbeatInterval;
            while (true)
            {
                if (latest > lastSent)
                {
                    var sent = await SendFromLogAsync(siteId, lastSent, write, cancellationToken);
                    if (sent < latest)
                    {
                        // The log was pruned past what this client still needs.
                        return SyncErrors.SequenceUnavailable(sent, latest, latest);
                    }

                    lastSent = sent;
                }

                if (await WaitForAnnouncementAsync(subscription, nextHeartbeat - clock.GetUtcNow(), cancellationToken) is { } announced)
                {
                    latest = announced;
                    continue;
                }

                await write(SiteStreamItem.Heartbeat(lastSent), cancellationToken);
                await status.HeartbeatAsync(siteId, cancellationToken);
                nextHeartbeat = clock.GetUtcNow() + _options.HeartbeatInterval;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The client went away or the server is shutting down: a normal end of stream.
            return Result.Success();
        }
        finally
        {
            metrics.StreamClosed(siteId);
            await status.StreamClosedAsync(siteId);
        }
    }

    /// <returns>The latest sequence announced, or null when the wait ran out.</returns>
    private async Task<long?> WaitForAnnouncementAsync(ISiteChangeSubscription subscription, TimeSpan wait, CancellationToken cancellationToken)
    {
        if (wait <= TimeSpan.Zero)
        {
            return null;
        }

        using var timeout = new CancellationTokenSource(wait, clock);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            return await subscription.LatestSequence.ReadAsync(linked.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    /// <returns>The last sequence sent: the end of the log, or the last one before a hole.</returns>
    private async Task<long> SendFromLogAsync(Guid siteId, long after, Func<SiteStreamItem, CancellationToken, Task> write, CancellationToken cancellationToken)
    {
        var last = after;
        while (true)
        {
            var batch = await changeLog.ReadChangesAsync(siteId, last, _options.ReadBatchSize, cancellationToken);
            foreach (var change in batch)
            {
                if (change.Sequence != last + 1)
                {
                    return last;
                }

                await SendAsync(change, write, cancellationToken);
                last = change.Sequence;
            }

            if (batch.Count == 0)
            {
                return last;
            }

            await status.DeliveredAsync(siteId, last, cancellationToken);
        }
    }

    private async Task SendAsync(SiteChangeRecord change, Func<SiteStreamItem, CancellationToken, Task> write, CancellationToken cancellationToken)
    {
        await write(SiteStreamItem.ForChange(change), cancellationToken);
        metrics.RecordPropagation(clock.GetUtcNow() - change.ChangedAt);
    }
}
