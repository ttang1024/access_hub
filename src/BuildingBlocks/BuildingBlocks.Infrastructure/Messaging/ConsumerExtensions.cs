using AccessHub.BuildingBlocks.Application;
using MassTransit;

namespace AccessHub.BuildingBlocks.Infrastructure.Messaging;

/// <summary>Runs an application handler from a consumer.</summary>
public static class ConsumerExtensions
{
    /// <summary>
    /// Handles the message, throwing on a failed result: a failure is never swallowed, it goes through retry and then
    /// to the error queue.
    /// </summary>
    public static async Task ConsumeAsync<T>(this ICommandHandler<T> handler, ConsumeContext<T> context)
        where T : class
    {
        var result = await handler.HandleAsync(context.Message, context.CancellationToken);
        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Handling {typeof(T).Name} failed: {result.Error!.Code}: {result.Error.Message}");
        }
    }
}
