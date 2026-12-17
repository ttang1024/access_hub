namespace AccessHub.AccessControl.Application.Abstractions;

/// <summary>Tells this replica's open streams that their site's log has grown. Carries no changes: streams read the log.</summary>
public interface ISiteChangeFeed
{
    ISiteChangeSubscription Subscribe(Guid siteId);
}
