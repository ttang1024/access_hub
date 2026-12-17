using AccessHub.BuildingBlocks.Application;
using AccessHub.BuildingBlocks.Infrastructure.Messaging;
using AccessHub.Contracts.IntegrationEvents.Cardholder;
using MassTransit;

namespace AccessHub.EventIngestion.Infrastructure.Consumers;

public sealed class SiteKeyConsumer(ICommandHandler<SiteRegistered> registered, ICommandHandler<SiteApiKeyRotated> rotated)
    : IConsumer<SiteRegistered>, IConsumer<SiteApiKeyRotated>
{
    public Task Consume(ConsumeContext<SiteRegistered> context) => registered.ConsumeAsync(context);

    public Task Consume(ConsumeContext<SiteApiKeyRotated> context) => rotated.ConsumeAsync(context);
}
