using AccessHub.BuildingBlocks.Application;
using AccessHub.BuildingBlocks.Infrastructure.Messaging;
using AccessHub.Contracts.IntegrationEvents.AccessControl;
using AccessHub.Contracts.IntegrationEvents.EventIngestion;
using MassTransit;

namespace AccessHub.Alarm.Infrastructure.Consumers;

public sealed class AlarmRulesConsumer(ICommandHandler<DoorEventsRecorded> doorEvents, ICommandHandler<StaleAccessGranted> staleGrants)
    : IConsumer<DoorEventsRecorded>, IConsumer<StaleAccessGranted>
{
    public Task Consume(ConsumeContext<DoorEventsRecorded> context) => doorEvents.ConsumeAsync(context);

    public Task Consume(ConsumeContext<StaleAccessGranted> context) => staleGrants.ConsumeAsync(context);
}
