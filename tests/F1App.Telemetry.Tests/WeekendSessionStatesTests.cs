using F1App.Domain;

namespace F1App.Telemetry.Tests;

public sealed class WeekendSessionStatesTests
{
    private static readonly DateTimeOffset Day1 = new(2026, 3, 6, 9, 0, 0, TimeSpan.Zero);

    private static WeekendSchedule Schedule() => new(
        MeetingKey: 1300,
        MeetingName: "Test Circuit 2026",
        Circuit: new Circuit("test", "Test", "Test", "Nowhere"),
        Sessions:
        [
            new SessionSlot(1, "Practice 1", "Practice", Day1, Day1.AddHours(1), "OpenF1"),
            new SessionSlot(2, "Qualifying", "Qualifying", Day1.AddDays(1), Day1.AddDays(1).AddHours(1), "OpenF1"),
            new SessionSlot(3, "Race", "Race", Day1.AddDays(2), Day1.AddDays(2).AddHours(2), "OpenF1"),
        ]);

    [Fact]
    public void BeforeTheWeekend_OnlyTheFirstSessionIsNext()
    {
        var states = WeekendSessionStates.Evaluate(Schedule(), Day1.AddDays(-3));

        Assert.Equal(
            [WeekendSessionStatus.Next, WeekendSessionStatus.Upcoming, WeekendSessionStatus.Upcoming],
            states.ToArray());
    }

    [Fact]
    public void DuringARace_EarlierSessionsAreCompletedAndTheRaceIsInProgress()
    {
        var states = WeekendSessionStates.Evaluate(Schedule(), Day1.AddDays(2).AddMinutes(20));

        Assert.Equal(
            [WeekendSessionStatus.Completed, WeekendSessionStatus.Completed, WeekendSessionStatus.InProgress],
            states.ToArray());
    }

    [Fact]
    public void JustAfterARace_ItIsResultsPendingNotCompleted()
    {
        var states = WeekendSessionStates.Evaluate(Schedule(), Day1.AddDays(2).AddHours(2).AddMinutes(5));

        Assert.Equal(WeekendSessionStatus.ResultsPending, states[^1]);
    }

    [Fact]
    public void AfterPublicationDelay_TheSessionIsCompleted()
    {
        var states = WeekendSessionStates.Evaluate(Schedule(), Day1.AddDays(2).AddHours(2).AddMinutes(31));

        Assert.Equal(WeekendSessionStatus.Completed, states[^1]);
    }

    [Fact]
    public void Labels_NeverUseTheBareNextWord()
    {
        Assert.Equal("Next session", WeekendSessionStates.Label(WeekendSessionStatus.Next));
        Assert.Equal("In progress", WeekendSessionStates.Label(WeekendSessionStatus.InProgress));
        Assert.Equal("Results pending", WeekendSessionStates.Label(WeekendSessionStatus.ResultsPending));
        Assert.Equal("Completed", WeekendSessionStates.Label(WeekendSessionStatus.Completed));
    }
}
