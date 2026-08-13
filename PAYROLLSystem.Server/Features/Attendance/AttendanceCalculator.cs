namespace PAYROLLSystem.Server.Features.Attendance;

/// <summary>The scheduled shift for one day, as the calculator needs it.</summary>
public record DaySchedule(
    TimeOnly? Start,
    TimeOnly? End,
    int BreakMinutes,
    bool IsRestDay,
    int GraceMinutes,
    decimal StandardHours);

/// <summary>Raw clock punches for one day.</summary>
public record PunchSet(
    TimeOnly? TimeIn,
    TimeOnly? TimeOut,
    TimeOnly? BreakOut = null,
    TimeOnly? BreakIn = null);

public record ComputedHours
{
    public decimal WorkedHours { get; init; }
    public decimal RegularHours { get; init; }
    public decimal OvertimeHours { get; init; }
    public decimal NightDifferentialHours { get; init; }
    public decimal LateMinutes { get; init; }
    public decimal UndertimeMinutes { get; init; }

    /// <summary>Set when the night differential had to be apportioned rather than measured.</summary>
    public bool NightDifferentialIsApportioned { get; init; }
}

/// <summary>
/// Turns clock punches into the hour buckets payroll pays from. Pure arithmetic with no
/// database access, so it can be tested against hand-computed cases — which matters,
/// because everything downstream multiplies these numbers by money.
///
/// All internal work is in minutes from midnight of the work date. A punch-out earlier
/// than the punch-in means the shift crossed midnight, and is carried past 1440 rather
/// than wrapping, so graveyard shifts and the night-differential window compose correctly.
/// </summary>
public static class AttendanceCalculator
{
    private const int MinutesPerDay = 1440;

    public static ComputedHours Compute(
        PunchSet punches,
        DaySchedule schedule,
        TimeOnly nightDifferentialStart,
        TimeOnly nightDifferentialEnd)
    {
        if (punches.TimeIn is not { } timeIn || punches.TimeOut is not { } timeOut)
        {
            // No punches: nothing worked. Absence itself is decided by the caller,
            // which knows about approved leave and holidays.
            return new ComputedHours();
        }

        var start = timeIn.ToMinutes();
        var end = timeOut.ToMinutes();

        if (end <= start)
        {
            end += MinutesPerDay;
        }

        var (segments, breakWasPunched) = BuildWorkedSegments(start, end, punches);
        var workedMinutes = segments.Sum(segment => segment.End - segment.Start);

        var apportioned = false;

        // Break punches that fall outside the shift are unusable, so the day falls back
        // to the scheduled allowance — otherwise nonsense punches would silently gift
        // the employee a paid break.
        if (!breakWasPunched && schedule.BreakMinutes > 0)
        {
            workedMinutes = Math.Max(0, workedMinutes - schedule.BreakMinutes);
            apportioned = true;
        }

        var nightMinutes = segments.Sum(segment =>
            NightOverlapMinutes(segment.Start, segment.End, nightDifferentialStart, nightDifferentialEnd));

        if (apportioned && nightMinutes > 0)
        {
            // The break was not punched, so we cannot know whether it fell inside the
            // night window. Reduce night minutes by the same proportion the break took
            // out of the shift, rather than inventing a break time.
            var span = segments.Sum(segment => segment.End - segment.Start);

            if (span > 0)
            {
                nightMinutes = (int)Math.Round(nightMinutes * (workedMinutes / (double)span));
            }
        }

        var (late, undertime) = LatenessAndUndertime(start, end, schedule);

        var standardMinutes = (int)Math.Round(schedule.StandardHours * 60);
        var regularMinutes = Math.Min(workedMinutes, standardMinutes);
        var overtimeMinutes = Math.Max(0, workedMinutes - standardMinutes);

        return new ComputedHours
        {
            WorkedHours = ToHours(workedMinutes),
            RegularHours = ToHours(regularMinutes),
            OvertimeHours = ToHours(overtimeMinutes),
            NightDifferentialHours = ToHours(nightMinutes),
            LateMinutes = late,
            UndertimeMinutes = undertime,
            NightDifferentialIsApportioned = apportioned && nightMinutes > 0
        };
    }

    /// <summary>
    /// Worked time split around a punched break. Reports whether the break punches were
    /// actually usable — when they are not, the caller falls back to the scheduled
    /// break allowance instead of treating the day as break-free.
    /// </summary>
    private static (List<(int Start, int End)> Segments, bool BreakWasPunched) BuildWorkedSegments(
        int start, int end, PunchSet punches)
    {
        if (punches.BreakOut is not { } breakOut || punches.BreakIn is not { } breakIn)
        {
            return ([(start, end)], false);
        }

        var outAt = Carry(breakOut.ToMinutes(), start);
        var inAt = Carry(breakIn.ToMinutes(), outAt);

        // A break outside the shift is not a break; ignore it rather than produce
        // negative worked time.
        if (outAt < start || inAt > end || inAt < outAt)
        {
            return ([(start, end)], false);
        }

        return ([(start, outAt), (inAt, end)], true);
    }

    /// <summary>Pushes a time past midnight when it reads as earlier than the point it must follow.</summary>
    private static int Carry(int minutes, int mustFollow) =>
        minutes < mustFollow ? minutes + MinutesPerDay : minutes;

    /// <summary>
    /// Minutes of [start, end) inside the night-differential window. The window wraps
    /// midnight, so both the previous night's tail and the current night's are tested —
    /// a 04:00 start earns the differential from the window that opened the evening before.
    /// </summary>
    private static int NightOverlapMinutes(int start, int end, TimeOnly windowStart, TimeOnly windowEnd)
    {
        var open = windowStart.ToMinutes();
        var close = windowEnd.ToMinutes();

        if (close <= open)
        {
            close += MinutesPerDay;
        }

        var total = 0;

        // Previous night, tonight, and the following night cover any single shift.
        for (var day = -1; day <= 1; day++)
        {
            var offset = day * MinutesPerDay;
            total += Overlap(start, end, open + offset, close + offset);
        }

        return total;
    }

    private static int Overlap(int aStart, int aEnd, int bStart, int bEnd) =>
        Math.Max(0, Math.Min(aEnd, bEnd) - Math.Max(aStart, bStart));

    private static (decimal Late, decimal Undertime) LatenessAndUndertime(
        int start, int end, DaySchedule schedule)
    {
        if (schedule.Start is not { } scheduledStart || schedule.End is not { } scheduledEnd)
        {
            return (0m, 0m);
        }

        var scheduleStart = scheduledStart.ToMinutes();
        var scheduleEnd = scheduledEnd.ToMinutes();

        if (scheduleEnd <= scheduleStart)
        {
            scheduleEnd += MinutesPerDay;
        }

        // Arriving within the grace period costs nothing. Past it, the whole delay
        // counts from the scheduled start — grace forgives punctuality, not lateness.
        var minutesLate = start - scheduleStart;
        var late = minutesLate > schedule.GraceMinutes ? minutesLate : 0;

        var undertime = Math.Max(0, scheduleEnd - end);

        return (late, undertime);
    }

    private static decimal ToHours(int minutes) =>
        Math.Round(minutes / 60m, 4, MidpointRounding.AwayFromZero);

    private static int ToMinutes(this TimeOnly time) => (time.Hour * 60) + time.Minute;
}
