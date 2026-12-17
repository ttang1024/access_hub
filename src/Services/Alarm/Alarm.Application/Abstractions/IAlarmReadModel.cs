using AccessHub.BuildingBlocks.Application;

namespace AccessHub.Alarm.Application.Abstractions;

public interface IAlarmReadModel
{
    Task<AlarmDto?> GetAsync(Guid alarmId, CancellationToken cancellationToken);

    /// <summary>Lists alarms, newest first.</summary>
    /// <param name="filter">One of <see cref="Domain.AlarmStatus.Filters"/>, or null for all.</param>
    /// <param name="page">Paging.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    Task<PagedResult<AlarmDto>> ListAsync(string? filter, PageRequest page, CancellationToken cancellationToken);
}
