using F1App.Domain;

namespace F1App.Telemetry.Tests;

public sealed class SessionReminderCalculatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 6, 9, 0, 0, TimeSpan.Zero);

    private static WeekendSchedule Schedule() => new(
        MeetingKey: 1300,
        MeetingName: "Test Circuit 2026",
        Circuit: new Circuit("test", "Test", "Test", "Nowhere"),
        Sessions:
        [
            new SessionSlot(10, "Practice 1", "Practice", Now.AddHours(1), Now.AddHours(2), "OpenF1"),
            new SessionSlot(11, "Qualifying", "Qualifying", Now.AddDays(1), Now.AddDays(1).AddHours(1), "OpenF1"),
            new SessionSlot(12, "Race", "Race", Now.AddDays(2), Now.AddDays(2).AddHours(2), "OpenF1"),
        ]);

    [Fact]
    public void Plan_SchedulesPublishedSessionsFifteenMinutesBeforeStart()
    {
        var plan = SessionReminderCalculator.Plan(Schedule(), Now);

        Assert.Equal(3, plan.Length);
        Assert.Equal(["session:10", "session:11", "session:12"], plan.Select(static reminder => reminder.Identity));
        Assert.Equal(Now.AddHours(1), plan[0].Start);
        Assert.Equal(Now.AddMinutes(45), plan[0].RemindAt);
        Assert.Equal(TimeSpan.FromMinutes(15), plan[0].Start - plan[0].RemindAt);
        Assert.Equal("Practice 1", plan[0].Name);
        Assert.Equal("Test Circuit 2026", plan[0].MeetingName);
    }

    [Fact]
    public void Plan_AtTheFifteenMinuteBoundaryOrAlreadyStarted_SkipsTheSession()
    {
        var boundary = new SessionReminderCandidate(
            "boundary", "Meeting", "Race", "Race", Now.AddMinutes(15));

        Assert.Empty(SessionReminderCalculator.Plan([boundary], Now));
        Assert.Single(SessionReminderCalculator.Plan([boundary], Now.AddTicks(-1)));

        var started = new SessionReminderCandidate(
            "started", "Meeting", "Qualifying", "Qualifying", Now);
        var past = new SessionReminderCandidate(
            "past", "Meeting", "Practice 1", "Practice", Now.AddMinutes(-20));

        Assert.Empty(SessionReminderCalculator.Plan([started, past], Now));
    }

    [Fact]
    public void Plan_SkipsUnknownAndCancelledSessions()
    {
        var candidates = new[]
        {
            new SessionReminderCandidate("known", "Meeting", "Practice 1", "Practice", Now.AddHours(1)),
            new SessionReminderCandidate("unknown", "Meeting", "Practice 2", "Practice", null),
            new SessionReminderCandidate("cancelled", "Meeting", "Race", "Race", Now.AddHours(2), IsCancelled: true),
        };

        var plan = SessionReminderCalculator.Plan(candidates, Now);

        var reminder = Assert.Single(plan);
        Assert.Equal("known", reminder.Identity);
    }

    [Fact]
    public void Plan_UsesThePublishedAbsoluteInstantAcrossOffsets()
    {
        var plusTwo = new DateTimeOffset(2026, 3, 6, 17, 0, 0, TimeSpan.FromHours(2));
        var utc = new DateTimeOffset(2026, 3, 6, 15, 0, 0, TimeSpan.Zero);

        var shifted = SessionReminderCalculator.Plan(
            [new SessionReminderCandidate("shifted", "Meeting", "Race", "Race", plusTwo)], Now);
        var zero = SessionReminderCalculator.Plan(
            [new SessionReminderCandidate("zero", "Meeting", "Race", "Race", utc)], Now);

        Assert.Equal(new DateTimeOffset(2026, 3, 6, 14, 45, 0, TimeSpan.Zero), shifted[0].RemindAt.ToUniversalTime());
        Assert.Equal(shifted[0].RemindAt.ToUniversalTime(), zero[0].RemindAt.ToUniversalTime());
        Assert.Equal(TimeSpan.FromHours(2), shifted[0].Start.Offset);
    }

    [Fact]
    public void Plan_DeduplicatesBySessionIdentityKeepingTheEarliestStart()
    {
        var later = new SessionReminderCandidate("same", "Meeting", "Practice 1", "Practice", Now.AddHours(2));
        var earlier = new SessionReminderCandidate("same", "Meeting", "Practice 1", "Practice", Now.AddHours(1));

        var plan = SessionReminderCalculator.Plan([later, earlier], Now);

        var reminder = Assert.Single(plan);
        Assert.Equal(Now.AddHours(1), reminder.Start);
    }

    [Fact]
    public void Plan_FromSchedule_UsesSessionKeysAndStableSlotIdentities()
    {
        var schedule = new WeekendSchedule(
            MeetingKey: 0,
            MeetingName: "Blacktop GP",
            Circuit: new Circuit("blacktop", "Blacktop", "Blacktop", "Nowhere"),
            Sessions:
            [
                new SessionSlot(null, "Race", "Race", Now.AddHours(24), Now.AddHours(26), "Blacktop"),
                new SessionSlot(null, "Race", "Race", Now.AddHours(48), Now.AddHours(50), "Blacktop"),
            ]);

        var plan = SessionReminderCalculator.Plan(schedule, Now);

        Assert.Equal(2, plan.Length);
        Assert.All(plan, reminder => Assert.StartsWith("slot:Blacktop GP:Race:Race:", reminder.Identity));
        Assert.NotEqual(plan[0].Identity, plan[1].Identity);
    }

    [Fact]
    public void Reconcile_RemovesStaleRemindersAndAddsNewOrMovedOnes()
    {
        var unchanged = new SessionReminder("a", "Meeting", "Practice 1", "Practice", Now.AddHours(1), Now.AddMinutes(45));
        var movedOld = new SessionReminder("b", "Meeting", "Qualifying", "Qualifying", Now.AddHours(2), Now.AddMinutes(105));
        var stale = new SessionReminder("c", "Meeting", "Race", "Race", Now.AddHours(3), Now.AddMinutes(165));
        var movedNew = movedOld with { Start = Now.AddHours(4), RemindAt = Now.AddMinutes(225) };
        var added = new SessionReminder("d", "Meeting", "Sprint", "Sprint", Now.AddHours(5), Now.AddMinutes(285));

        var changes = SessionReminderCalculator.Reconcile(
            [unchanged, movedOld, stale],
            [unchanged, movedNew, added]);

        Assert.Equal(["b", "d"], changes.ToSchedule.Select(static reminder => reminder.Identity));
        Assert.Equal(["b", "c"], changes.ToCancel.Select(static reminder => reminder.Identity));
    }

    [Fact]
    public void Reconcile_UnchangedPlan_ProducesNoChanges()
    {
        var plan = SessionReminderCalculator.Plan(Schedule(), Now);

        var changes = SessionReminderCalculator.Reconcile(plan, plan);

        Assert.Empty(changes.ToSchedule);
        Assert.Empty(changes.ToCancel);
    }
}
