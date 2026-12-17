using System.Threading.Channels;

namespace AccessHub.AccessControl.Application.Abstractions;

public interface ISiteChangeSubscription : IDisposable
{
    /// <summary>The site's latest committed sequence. Only the newest unread value is kept.</summary>
    ChannelReader<long> LatestSequence { get; }
}
