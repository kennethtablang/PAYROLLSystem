using PAYROLLSystem.Server.Features.Attendance;

namespace PAYROLLSystem.Tests;

/// <summary>
/// Every expectation here is worked out by hand in the comment above it. If a test
/// fails, the comment is the specification and the code is what is wrong.
/// </summary>
public class AttendanceCalculatorTests
{
    private static readonly TimeOnly NightStart = new(22, 0);
    private static readonly TimeOnly NightEnd = new(6, 0);

    /// <summary>Standard 08:00–17:00 office day, one hour unpaid lunch, 15 minutes grace.</summary>
    private static DaySchedule OfficeDay(int graceMinutes = 15) =>
        new(new TimeOnly(8, 0), new TimeOnly(17, 0), BreakMinutes: 60,
            IsRestDay: false, GraceMinutes: graceMinutes, StandardHours: 8m);

    private static ComputedHours Compute(PunchSet punches, DaySchedule schedule) =>
        AttendanceCalculator.Compute(punches, schedule, NightStart, NightEnd);

    // 08:00–17:00 = 9h span, less 60 min break = 8h worked, all regular.
    [Fact]
    public void FullDay_YieldsEightRegularHours()
    {
        var result = Compute(new PunchSet(new TimeOnly(8, 0), new TimeOnly(17, 0)), OfficeDay());

        Assert.Equal(8m, result.WorkedHours);
        Assert.Equal(8m, result.RegularHours);
        Assert.Equal(0m, result.OvertimeHours);
        Assert.Equal(0m, result.LateMinutes);
        Assert.Equal(0m, result.UndertimeMinutes);
        Assert.Equal(0m, result.NightDifferentialHours);
    }

    // Arrives 08:10 with 15 min grace — inside grace, so nothing is deducted.
    [Fact]
    public void ArrivalWithinGrace_IsNotLate()
    {
        var result = Compute(new PunchSet(new TimeOnly(8, 10), new TimeOnly(17, 0)), OfficeDay());

        Assert.Equal(0m, result.LateMinutes);
    }

    // Arrives 08:20, past the 15 min grace. Grace forgives punctuality, not lateness,
    // so the full 20 minutes from the scheduled 08:00 start counts.
    [Fact]
    public void ArrivalPastGrace_CountsFromScheduledStart()
    {
        var result = Compute(new PunchSet(new TimeOnly(8, 20), new TimeOnly(17, 0)), OfficeDay());

        Assert.Equal(20m, result.LateMinutes);
    }

    // Leaves 15:30, 90 minutes before the 17:00 schedule end.
    [Fact]
    public void EarlyDeparture_IsUndertime()
    {
        var result = Compute(new PunchSet(new TimeOnly(8, 0), new TimeOnly(15, 30)), OfficeDay());

        Assert.Equal(90m, result.UndertimeMinutes);
        // 7.5h span less 60 min break = 6.5h worked.
        Assert.Equal(6.5m, result.WorkedHours);
    }

    // 08:00–20:00 = 12h span, less 60 min break = 11h worked.
    // First 8h regular, remaining 3h overtime.
    [Fact]
    public void HoursBeyondStandard_BecomeOvertime()
    {
        var result = Compute(new PunchSet(new TimeOnly(8, 0), new TimeOnly(20, 0)), OfficeDay());

        Assert.Equal(11m, result.WorkedHours);
        Assert.Equal(8m, result.RegularHours);
        Assert.Equal(3m, result.OvertimeHours);
    }

    // Graveyard: 22:00–06:00 crosses midnight. 8h span, break punched 02:00–02:30,
    // so 7.5h worked. The entire shift sits inside the 22:00–06:00 window, less the
    // punched break, so night differential is 7.5h.
    [Fact]
    public void GraveyardShift_CrossesMidnightAndEarnsNightDifferential()
    {
        var schedule = new DaySchedule(
            new TimeOnly(22, 0), new TimeOnly(6, 0), BreakMinutes: 30,
            IsRestDay: false, GraceMinutes: 15, StandardHours: 8m);

        var result = Compute(
            new PunchSet(new TimeOnly(22, 0), new TimeOnly(6, 0), new TimeOnly(2, 0), new TimeOnly(2, 30)),
            schedule);

        Assert.Equal(7.5m, result.WorkedHours);
        Assert.Equal(7.5m, result.NightDifferentialHours);
        Assert.False(result.NightDifferentialIsApportioned);
    }

    // An early shift 04:00–13:00 overlaps the window that OPENED the previous evening
    // and closes at 06:00 today: 04:00–06:00 = 2h of night differential.
    // Span 9h less 60 min break = 8h worked; night hours apportioned 2 × (8/9) = 1.7778h.
    [Fact]
    public void EarlyMorningShift_EarnsDifferentialFromPreviousNightsWindow()
    {
        var schedule = new DaySchedule(
            new TimeOnly(4, 0), new TimeOnly(13, 0), BreakMinutes: 60,
            IsRestDay: false, GraceMinutes: 15, StandardHours: 8m);

        var result = Compute(new PunchSet(new TimeOnly(4, 0), new TimeOnly(13, 0)), schedule);

        Assert.Equal(8m, result.WorkedHours);
        Assert.True(result.NightDifferentialIsApportioned);

        // 120 night minutes × (480 worked / 540 span) = 106.67 → 107 minutes = 1.7833h
        Assert.Equal(1.7833m, result.NightDifferentialHours);
    }

    // A punched break gives an exact night figure rather than an apportioned one.
    // 20:00–04:00 = 8h span; break 23:00–00:00 punched, so 7h worked.
    // Night window 22:00–04:00 is 6h, less the 1h break inside it = 5h.
    [Fact]
    public void PunchedBreakInsideNightWindow_IsExcludedExactly()
    {
        var schedule = new DaySchedule(
            new TimeOnly(20, 0), new TimeOnly(4, 0), BreakMinutes: 60,
            IsRestDay: false, GraceMinutes: 0, StandardHours: 8m);

        var result = Compute(
            new PunchSet(new TimeOnly(20, 0), new TimeOnly(4, 0), new TimeOnly(23, 0), new TimeOnly(0, 0)),
            schedule);

        Assert.Equal(7m, result.WorkedHours);
        Assert.Equal(5m, result.NightDifferentialHours);
        Assert.False(result.NightDifferentialIsApportioned);
    }

    // Boundary: a shift ending exactly at 22:00 touches the window without entering it.
    [Fact]
    public void ShiftEndingExactlyAtWindowOpen_EarnsNoDifferential()
    {
        var schedule = new DaySchedule(
            new TimeOnly(13, 0), new TimeOnly(22, 0), BreakMinutes: 60,
            IsRestDay: false, GraceMinutes: 0, StandardHours: 8m);

        var result = Compute(new PunchSet(new TimeOnly(13, 0), new TimeOnly(22, 0)), schedule);

        Assert.Equal(8m, result.WorkedHours);
        Assert.Equal(0m, result.NightDifferentialHours);
    }

    // Boundary: one minute past 22:00 earns exactly one minute.
    [Fact]
    public void OneMinutePastWindowOpen_EarnsOneMinute()
    {
        var schedule = new DaySchedule(
            new TimeOnly(13, 0), new TimeOnly(22, 1), BreakMinutes: 0,
            IsRestDay: false, GraceMinutes: 0, StandardHours: 8m);

        var result = Compute(new PunchSet(new TimeOnly(13, 0), new TimeOnly(22, 1)), schedule);

        // 1 minute = 0.0167h
        Assert.Equal(0.0167m, result.NightDifferentialHours);
    }

    [Fact]
    public void MissingPunches_ProduceNothing()
    {
        var result = Compute(new PunchSet(null, null), OfficeDay());

        Assert.Equal(0m, result.WorkedHours);
        Assert.Equal(0m, result.RegularHours);
        Assert.Equal(0m, result.NightDifferentialHours);
    }

    [Fact]
    public void PunchOutWithoutPunchIn_ProducesNothing()
    {
        var result = Compute(new PunchSet(null, new TimeOnly(17, 0)), OfficeDay());

        Assert.Equal(0m, result.WorkedHours);
    }

    // A break recorded outside the shift is nonsense data; it must not create
    // negative worked time.
    [Fact]
    public void BreakOutsideShift_IsIgnoredRatherThanSubtracted()
    {
        var result = Compute(
            new PunchSet(new TimeOnly(8, 0), new TimeOnly(17, 0), new TimeOnly(5, 0), new TimeOnly(5, 30)),
            OfficeDay());

        Assert.True(result.WorkedHours > 0m);
        Assert.Equal(8m, result.WorkedHours);
    }

    // A rest day has no scheduled start or end, so nothing is late or undertime —
    // but every hour worked still counts, and all of it is overtime beyond standard.
    [Fact]
    public void RestDayWithoutSchedule_HasNoLatenessButStillCountsHours()
    {
        var restDay = new DaySchedule(
            Start: null, End: null, BreakMinutes: 0,
            IsRestDay: true, GraceMinutes: 0, StandardHours: 8m);

        var result = Compute(new PunchSet(new TimeOnly(9, 0), new TimeOnly(14, 0)), restDay);

        Assert.Equal(5m, result.WorkedHours);
        Assert.Equal(5m, result.RegularHours);
        Assert.Equal(0m, result.LateMinutes);
        Assert.Equal(0m, result.UndertimeMinutes);
    }

    // A 24-hour span must not fold back to zero.
    [Fact]
    public void IdenticalInAndOut_IsTreatedAsAFullDay()
    {
        var schedule = new DaySchedule(
            new TimeOnly(8, 0), new TimeOnly(8, 0), BreakMinutes: 0,
            IsRestDay: false, GraceMinutes: 0, StandardHours: 8m);

        var result = Compute(new PunchSet(new TimeOnly(8, 0), new TimeOnly(8, 0)), schedule);

        Assert.Equal(24m, result.WorkedHours);
        Assert.Equal(8m, result.RegularHours);
        Assert.Equal(16m, result.OvertimeHours);
    }
}
