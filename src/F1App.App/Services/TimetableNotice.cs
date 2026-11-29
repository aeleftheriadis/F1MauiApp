namespace F1App.Services;

/// <summary>
/// The sentence a timetable without telemetry gets on screen.
/// </summary>
/// <remarks>
/// One spelling, because three screens show a Blacktop timetable and a reader should not have to work out whether
/// "timings only", "no telemetry behind it" and "no session data" are three different states. They are one state:
/// times without a session key, so nothing can be replayed.
/// </remarks>
public static class TimetableNotice
{
    /// <summary>Shown beside the replay affordance, and in the hub's status line.</summary>
    public const string TimingsOnly = "this timetable is timings only";
}
