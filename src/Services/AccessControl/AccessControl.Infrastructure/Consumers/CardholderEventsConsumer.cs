using AccessHub.BuildingBlocks.Application;
using AccessHub.BuildingBlocks.Infrastructure.Messaging;
using AccessHub.Contracts.IntegrationEvents.Cardholder;
using MassTransit;

namespace AccessHub.AccessControl.Infrastructure.Consumers;

/// <summary>
/// Projects Cardholder events into the read model and site change logs. The inbox deduplicates redelivered messages;
/// the version check and the recompute-and-diff projection make every event naturally idempotent as well.
/// </summary>
public sealed class CardholderEventsConsumer(
    ICommandHandler<SiteRegistered> siteRegistered,
    ICommandHandler<SiteApiKeyRotated> siteKeyRotated,
    ICommandHandler<DoorRegistered> doorRegistered,
    ICommandHandler<AccessGroupChanged> accessGroupChanged,
    ICommandHandler<CardholderChanged> cardholderChanged,
    ICommandHandler<CardIssued> cardIssued,
    ICommandHandler<CardRevoked> cardRevoked)
    : IConsumer<SiteRegistered>, IConsumer<SiteApiKeyRotated>, IConsumer<DoorRegistered>, IConsumer<AccessGroupChanged>,
      IConsumer<CardholderChanged>, IConsumer<CardIssued>, IConsumer<CardRevoked>
{
    public Task Consume(ConsumeContext<SiteRegistered> context) => siteRegistered.ConsumeAsync(context);

    public Task Consume(ConsumeContext<SiteApiKeyRotated> context) => siteKeyRotated.ConsumeAsync(context);

    public Task Consume(ConsumeContext<DoorRegistered> context) => doorRegistered.ConsumeAsync(context);

    public Task Consume(ConsumeContext<AccessGroupChanged> context) => accessGroupChanged.ConsumeAsync(context);

    public Task Consume(ConsumeContext<CardholderChanged> context) => cardholderChanged.ConsumeAsync(context);

    public Task Consume(ConsumeContext<CardIssued> context) => cardIssued.ConsumeAsync(context);

    public Task Consume(ConsumeContext<CardRevoked> context) => cardRevoked.ConsumeAsync(context);
}
