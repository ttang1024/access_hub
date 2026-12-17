using AccessHub.BuildingBlocks.Application;
using AccessHub.BuildingBlocks.Infrastructure.Messaging;
using AccessHub.Contracts.IntegrationEvents.EventIngestion;
using MassTransit;

namespace AccessHub.AccessControl.Infrastructure.Consumers;

/// <summary>Checks a batch of grants for staleness in one transaction (the inbox deduplicates the batch).</summary>
public sealed class DoorEventsConsumer(ICommandHandler<DoorEventsRecorded> detectStaleGrants) : IConsumer<DoorEventsRecorded>
{
    public Task Consume(ConsumeContext<DoorEventsRecorded> context) => detectStaleGrants.ConsumeAsync(context);
}
