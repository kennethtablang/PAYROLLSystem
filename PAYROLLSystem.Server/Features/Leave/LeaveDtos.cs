using FluentValidation;
using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Features.Leave;

public record LeaveTypeDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsPaid { get; init; }
    public decimal DefaultDaysPerYear { get; init; }
    public bool CarryOverAllowed { get; init; }
    public decimal? MaxCarryOverDays { get; init; }
    public bool IsConvertibleToCash { get; init; }
    public bool IsStatutory { get; init; }
    public bool RequiresAttachment { get; init; }
    public bool IsActive { get; init; }
}

public record LeaveBalanceDto
{
    public Guid Id { get; init; }
    public Guid EmployeeId { get; init; }
    public string EmployeeNo { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;
    public Guid LeaveTypeId { get; init; }
    public string LeaveTypeCode { get; init; } = string.Empty;
    public string LeaveTypeName { get; init; } = string.Empty;
    public int Year { get; init; }
    public decimal OpeningBalance { get; init; }
    public decimal Credited { get; init; }
    public decimal Used { get; init; }
    public decimal Adjustment { get; init; }
    public decimal ConvertedToCash { get; init; }
    public decimal Remaining { get; init; }
}

public record LeaveRequestDto
{
    public Guid Id { get; init; }
    public Guid EmployeeId { get; init; }
    public string EmployeeNo { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;
    public Guid LeaveTypeId { get; init; }
    public string LeaveTypeCode { get; init; } = string.Empty;
    public string LeaveTypeName { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public decimal Days { get; init; }
    public bool IsHalfDay { get; init; }
    public bool IsPaid { get; init; }
    public string? Reason { get; init; }
    public ApprovalStatus Status { get; init; }
    public DateTimeOffset FiledOn { get; init; }
    public string? ApprovedBy { get; init; }
    public DateTimeOffset? DecidedOn { get; init; }
    public string? DecisionRemarks { get; init; }
}

public record FileLeaveRequest
{
    /// <summary>Ignored for self-service callers, who can only file for themselves.</summary>
    public Guid? EmployeeId { get; init; }

    public Guid LeaveTypeId { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public bool IsHalfDay { get; init; }
    public string? Reason { get; init; }
}

public record DecideLeaveRequest
{
    public bool Approve { get; init; }
    public string? Remarks { get; init; }
}

public record AccrueLeaveRequest
{
    public int Year { get; init; }

    /// <summary>Leave empty to credit every active employee.</summary>
    public Guid? EmployeeId { get; init; }
}

public record AdjustBalanceRequest
{
    public decimal Days { get; init; }
    public string Reason { get; init; } = string.Empty;
}

public class FileLeaveRequestValidator : AbstractValidator<FileLeaveRequest>
{
    public FileLeaveRequestValidator()
    {
        RuleFor(r => r.LeaveTypeId).NotEmpty().WithMessage("Choose a leave type.");
        RuleFor(r => r.StartDate).NotEqual(default(DateOnly)).WithMessage("Choose a start date.");

        RuleFor(r => r.EndDate)
            .GreaterThanOrEqualTo(r => r.StartDate)
            .WithMessage("The end date cannot precede the start date.");

        RuleFor(r => r)
            .Must(r => r.EndDate.DayNumber - r.StartDate.DayNumber <= 365)
            .WithMessage("A single request cannot span more than a year.");

        RuleFor(r => r.IsHalfDay)
            .Must((request, isHalfDay) => !isHalfDay || request.StartDate == request.EndDate)
            .WithMessage("A half day applies to a single date only.");

        RuleFor(r => r.Reason).MaximumLength(1000);
    }
}

public class AdjustBalanceRequestValidator : AbstractValidator<AdjustBalanceRequest>
{
    public AdjustBalanceRequestValidator()
    {
        RuleFor(r => r.Reason)
            .NotEmpty().WithMessage("Record why the balance is being adjusted.")
            .MaximumLength(500);

        RuleFor(r => r.Days).NotEqual(0).WithMessage("An adjustment of zero days does nothing.");
    }
}
