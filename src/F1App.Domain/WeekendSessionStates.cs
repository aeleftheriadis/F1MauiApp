using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>What the timetable itself says about one session at a given moment.</summary>
public enum WeekendSessionStatus
{
    /// <summary>Later than the next session.</summary>
    Upcoming,

    /// <summary>The earliest session that has not started.</summary>
    Next,

    /// <summary>Running now.</summary>
    InProgress,

    /// <summary>Ended recently and still waiting for publication.</summary>
    ResultsPending,

    /// <summary>Ended and past the publication wait.</summary>
    Completed,
}

/// <summary>Derives a plain-language state for every session without relying on colour.</summary>
public static class WeekendSessionStates
{
    /// <summary>Returns one state per session, in the schedule's running order.</summary>
    public static ImmutableArray<WeekendSessionStatus> Evaluate(
        WeekendSchedule schedule,
        DateTimeOffset now,
        TimeSpan? resultsDelay = null)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        var delay = resultsDelay ?? WeekendPhaseCalculator.PublicationDelay;
        var states = ImmutableArray.CreateBuilder<WeekendSessionStatus>(schedule.Sessions.Length);
        var nextAssigned = false;

        foreach (var session in schedule.Sessions)
        {
            if (now >= session.Start && now < session.End)
            {
                states.Add(WeekendSessionStatus.InProgress);
                nextAssigned = true;
            }
            else if (now >= session.End)
            {
                states.Add(now < session.End + delay
                    ? WeekendSessionStatus.ResultsPending
                    : WeekendSessionStatus.Completed);
            }
            else if (!nextAssigned)
            {
                states.Add(WeekendSessionStatus.Next);
                nextAssigned = true;
            }
            else
            {
                states.Add(WeekendSessionStatus.Upcoming);
            }
        }

        // A running session may come after an earlier upcoming row only in malformed data; marking the
        // earliest upcoming row as Next when nothing is running keeps the meaning deterministic.
        if (!nextAssigned)
        {
            for (var i = 0; i < states.Count; i++)
            {
                if (states[i] == WeekendSessionStatus.Upcoming)
                {
                    states[i] = WeekendSessionStatus.Next;
                    break;
                }
            }
        }

        return states.ToImmutable();
    }

    /// <summary>Human label for a session state.</summary>
    public static string Label(WeekendSessionStatus status) => status switch
    {
        WeekendSessionStatus.Next => "Next session",
        WeekendSessionStatus.InProgress => "In progress",
        WeekendSessionStatus.ResultsPending => "Results pending",
        WeekendSessionStatus.Completed => "Completed",
        _ => "Upcoming",
    };
}
