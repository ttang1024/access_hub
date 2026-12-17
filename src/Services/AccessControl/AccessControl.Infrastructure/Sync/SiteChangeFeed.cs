using System.Threading.Channels;
using AccessHub.AccessControl.Application.Abstractions;

namespace AccessHub.AccessControl.Infrastructure.Sync;

/// <summary>
/// This replica's open streams, grouped by site. No cross-replica messaging: every replica polls the shared log and
/// wakes only its own streams. A slow stream holds one number here, never a backlog.
/// </summary>
public sealed class SiteChangeFeed : ISiteChangeFeed
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, List<Subscription>> _sites = [];

    public ISiteChangeSubscription Subscribe(Guid siteId)
    {
        var subscription = new Subscription(this, siteId);
        lock (_gate)
        {
            if (!_sites.TryGetValue(siteId, out var subscriptions))
            {
                _sites[siteId] = subscriptions = [];
            }

            subscriptions.Add(subscription);
        }

        return subscription;
    }

    /// <summary>Sites with at least one open stream.</summary>
    public IReadOnlyList<Guid> SiteIds()
    {
        lock (_gate)
        {
            return _sites.Keys.ToList();
        }
    }

    public void Announce(Guid siteId, long latestSequence)
    {
        lock (_gate)
        {
            foreach (var subscription in _sites.GetValueOrDefault(siteId) ?? [])
            {
                subscription.Announce(latestSequence);
            }
        }
    }

    private void Remove(Subscription subscription)
    {
        lock (_gate)
        {
            if (_sites.TryGetValue(subscription.SiteId, out var subscriptions) && subscriptions.Remove(subscription) && subscriptions.Count == 0)
            {
                _sites.Remove(subscription.SiteId);
            }
        }
    }

    private sealed class Subscription(SiteChangeFeed feed, Guid siteId) : ISiteChangeSubscription
    {
        private readonly Channel<long> _channel = Channel.CreateBounded<long>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest });
        private long _announced = -1;

        public Guid SiteId { get; } = siteId;

        public ChannelReader<long> LatestSequence => _channel.Reader;

        public void Announce(long latestSequence)
        {
            if (latestSequence > _announced)
            {
                _announced = latestSequence;
                _channel.Writer.TryWrite(latestSequence);
            }
        }

        public void Dispose() => feed.Remove(this);
    }
}
