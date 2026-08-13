using FluentValidation;
using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Features.Attendance;

public record AttendanceRecordDto
{
    public Guid Id { get; init; }
    public Guid EmployeeId { get; init; }
    public string EmployeeNo { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;

    public DateOnly Date { get; init; }
    public TimeOnly? TimeIn { get; init; }
    public TimeOnly? TimeOut { get; init; }
    public TimeOnly? BreakOut { get; init; }
    public TimeOnly? BreakIn { get; init; }

    public bool IsRestDay { get; init; }
    public HolidayType? HolidayType { get; init; }
    public string? HolidayName { get; init; }
    public AttendanceStatus Status { get; init; }
    public AttendanceSource Source { get; init; }

    public decimal RegularHours { get; init; }
    public decimal OvertimeHoursRendered { get; init; }
    public decimal OvertimeHoursApproved { get; init; }
    public decimal NightDifferentialHours { get; init; }
    public decimal LateMinutes { get; init; }
    public decimal UndertimeMinutes { get; init; }

    public bool CrossesMidnight { get; init; }
    public bool IsLocked { get; init; }
    public string? Remarks { get; init; }
}

public record AttendanceWriteRequest
{
    public TimeOnly? TimeIn { get; init; }
    public TimeOnly? TimeOut { get; init; }
    public TimeOnly? BreakOut { get; init; }
    public TimeOnly? BreakIn { get; init; }
    public AttendanceStatus Status { get; init; } = AttendanceStatus.Present;
    public string? Remarks { get; init; }
}

public record GenerateAttendanceRequest
{
    /// <summary>Leave empty to generate for every active employee.</summary>
    public Guid? EmployeeId { get; init; }
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
}

public record AttendanceSummary
{
    public decimal DaysPresent { get; init; }
    public decimal DaysAbsent { get; init; }
    public decimal RegularHours { get; init; }
    public decimal OvertimeApproved { get; init; }
    public decimal NightDifferentialHours { get; init; }
    public decimal LateMinutes { get; init; }
    public decimal UndertimeMinutes { get; init; }
}

public record HolidayDto
{
    public Guid Id { get; init; }
    public DateOnly Date { get; init; }
    public string Name { get; init; } = string.Empty;
    public HolidayType Type { get; init; }
    public bool IsNationwide { get; init; }
    public string? Location { get; init; }
    public bool IsMovable { get; init; }
    public string? Remarks { get; init; }
}

public record HolidayWriteRequest
{
    public DateOnly Date { get; init; }
    public string Name { get; init; } = string.Empty;
    public HolidayType Type { get; init; } = HolidayType.RegularHoliday;
    public bool IsNationwide { get; init; } = true;
    public string? Location { get; init; }
    public bool IsMovable { get; init; }
    public string? Remarks { get; init; }
}

public record OvertimeRequestDto
{
    public Guid Id { get; init; }
    public Guid EmployeeId { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
    public DateOnly Date { get; init; }
    public TimeOnly? StartTime { get; init; }
    public TimeOnly? EndTime { get; init; }
    public decimal RequestedHours { get; init; }
    public decimal ApprovedHours { get; init; }
    public string? Reason { get; init; }
    public ApprovalStatus Status { get; init; }
    public DateTimeOffset FiledOn { get; init; }
    public string? ApprovedBy { get; init; }
    public string? DecisionRemarks { get; init; }
}

public record FileOvertimeRequest
{
    public Guid? EmployeeId { get; init; }
    public DateOnly Date { get; init; }
    public TimeOnly? StartTime { get; init; }
    public TimeOnly? EndTime { get; init; }
    public decimal RequestedHours { get; init; }
    public string? Reason { get; init; }
}

public record DecideRequest
{
    public bool Approve { get; init; }

    /// <summary>Approvers may trim the hours to what they are willing to credit.</summary>
    public decimal? ApprovedHours { get; init; }
    public string? Remarks { get; init; }
}

// ---- validators ---------------------------------------------------------

public class AttendanceWriteRequestValidator : AbstractValidator<AttendanceWriteRequest>
{
    public AttendanceWriteRequestValidator()
    {
        RuleFor(a => a.Remarks).MaximumLength(500);

        RuleFor(a => a.TimeOut)
            .NotNull()
            .WithMessage("Enter a time out, or clear the time in as well.")
            .When(a => a.TimeIn is not null && a.Status == AttendanceStatus.Present);

        RuleFor(a => a.TimeIn)
            .NotNull()
            .WithMessage("Enter a time in — a time out on its own cannot be costed.")
            .When(a => a.TimeOut is not null);
    }
}

public class GenerateAttendanceRequestValidator : AbstractValidator<GenerateAttendanceRequest>
{
    public GenerateAttendanceRequestValidator()
    {
        RuleFor(r => r.From).NotEqual(default(DateOnly)).WithMessage("Choose a start date.");
        RuleFor(r => r.To)
            .GreaterThanOrEqualTo(r => r.From)
            .WithMessage("The end date cannot precede the start date.");

        RuleFor(r => r)
            .Must(r => r.To.DayNumber - r.From.DayNumber <= 366)
            .WithMessage("Generate at most one year at a time.");
    }
}

public class HolidayWriteRequestValidator : AbstractValidator<HolidayWriteRequest>
{
    public HolidayWriteRequestValidator()
    {
        RuleFor(h => h.Date).NotEqual(default(DateOnly)).WithMessage("Choose a date.");
        RuleFor(h => h.Name).NotEmpty().WithMessage("Name the holiday.").MaximumLength(150);
        RuleFor(h => h.Location).MaximumLength(150);
        RuleFor(h => h.Remarks).MaximumLength(500);

        RuleFor(h => h.Location)
            .NotEmpty()
            .WithMessage("A local holiday needs the city or province it applies to.")
            .When(h => !h.IsNationwide);
    }
}

public class FileOvertimeRequestValidator : AbstractValidator<FileOvertimeRequest>
{
    public FileOvertimeRequestValidator()
    {
        RuleFor(o => o.Date).NotEqual(default(DateOnly)).WithMessage("Choose a date.");

        RuleFor(o => o.RequestedHours)
            .GreaterThan(0).WithMessage("Enter the hours worked beyond the shift.")
            .LessThanOrEqualTo(16).WithMessage("More than 16 hours of overtime in a day needs a correction, not a request.");

        RuleFor(o => o.Reason).MaximumLength(1000);
    }
}
