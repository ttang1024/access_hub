using AccessHub.Alarm.Application.Abstractions;
using AccessHub.Alarm.Domain;
using AccessHub.Alarm.Infrastructure.Sagas;
using AccessHub.BuildingBlocks.Application;
using Microsoft.EntityFrameworkCore;

namespace AccessHub.Alarm.Infrastructure.Persistence;

internal sealed class AlarmReadModel(AlarmDbContext db) : IAlarmReadModel
{
    public Task<AlarmDto?> GetAsync(Guid alarmId, CancellationToken cancellationToken) =>
        db.Alarms.AsNoTracking().Where(a => a.CorrelationId == alarmId).Select(ToDto).SingleOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<AlarmDto>> ListAsync(string? filter, PageRequest page, CancellationToken cancellationToken)
    {
        var query = filter switch
        {
            null => db.Alarms.AsNoTracking(),
            AlarmStatus.Open => db.Alarms.AsNoTracking().Where(a => a.CurrentState != AlarmStatus.Closed),
            _ => db.Alarms.AsNoTracking().Where(a => a.CurrentState == filter),
        };

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(a => a.RaisedAt).ThenBy(a => a.CorrelationId).Skip(page.Skip).Take(page.PageSize).Select(ToDto).ToListAsync(cancellationToken);
        return new PagedResult<AlarmDto>(items, page.Page, page.PageSize, total);
    }

    private static readonly System.Linq.Expressions.Expression<Func<AlarmState, AlarmDto>> ToDto = a => new AlarmDto(
        a.CorrelationId, a.Rule, a.Priority, a.CurrentState, a.Escalated, a.SiteId, a.DoorId, a.CardNumber, a.OccurrenceCount,
        a.RaisedAt, a.LastTriggeredAt, a.AcknowledgedBy, a.AcknowledgedAt, a.ClosedBy, a.ClosedAt, a.CloseNote);
}
