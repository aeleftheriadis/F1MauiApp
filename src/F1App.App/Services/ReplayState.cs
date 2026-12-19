using F1App.Telemetry.Replay;

namespace F1App.Services;

/// <summary>Lifecycle of one accepted replay request.</summary>
public enum ReplayPhase
{
    Idle,
    Loading,
    Ready,
    Paused,
    Ended,
    Unavailable,
}

/// <summary>Published as one reference so readers cannot mix labels, geometry and replay generations.</summary>
public sealed record ReplayState(
    long Generation, SessionRequest? Request, ReplayPhase Phase, ReplaySession? Session, string Status)
{
    /// <summary>A completed playback still owns its final recorded frame.</summary>
    public bool IsDrawable => Phase is ReplayPhase.Ready or ReplayPhase.Paused or ReplayPhase.Ended;

    public string Label => Session?.Label ?? Request?.Label ?? (Phase == ReplayPhase.Unavailable ? "no session" : "resolving session");
}
