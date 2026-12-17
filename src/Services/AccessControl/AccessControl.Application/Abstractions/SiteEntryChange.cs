namespace AccessHub.AccessControl.Application.Abstractions;

/// <summary>What a site should now hold for an entity. A null payload removes the entry.</summary>
public sealed record SiteEntryChange(Guid SiteId, Guid EntityId, string? Payload);
