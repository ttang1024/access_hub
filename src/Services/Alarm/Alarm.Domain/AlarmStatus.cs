namespace AccessHub.Alarm.Domain;

/// <summary>Lifecycle states. Names match the saga's state names.</summary>
public static class AlarmStatus
{
    public const string Raised = nameof(Raised);
    public const string Acknowledged = nameof(Acknowledged);
    public const string Closed = nameof(Closed);

    /// <summary>List filter matching every alarm that is not closed.</summary>
    public const string Open = "open";

    /// <summary>The values the list can be filtered by.</summary>
    public static readonly IReadOnlyList<string> Filters = [Open, Raised, Acknowledged, Closed];
}
