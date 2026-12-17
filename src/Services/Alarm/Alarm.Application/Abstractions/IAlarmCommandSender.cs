using AccessHub.Alarm.Application.Messages;

namespace AccessHub.Alarm.Application.Abstractions;

/// <summary>Sends a lifecycle command to the alarm saga and waits for its verdict.</summary>
public interface IAlarmCommandSender
{
    /// <summary>Returns null when the saga accepted the command, otherwise why it was rejected.</summary>
    Task<AlarmCommandRejected?> SendAsync<T>(T command, CancellationToken cancellationToken)
        where T : class;
}
