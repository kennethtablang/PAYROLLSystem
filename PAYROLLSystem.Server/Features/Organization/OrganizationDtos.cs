using FluentValidation;

namespace PAYROLLSystem.Server.Features.Organization;

public record DepartmentDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? CostCenter { get; init; }
    public bool IsActive { get; init; }
    public int EmployeeCount { get; init; }
}

public record DepartmentWriteRequest
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? CostCenter { get; init; }
    public bool IsActive { get; init; } = true;
}

public record PositionDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal? MinimumRate { get; init; }
    public decimal? MaximumRate { get; init; }
    public bool IsManagerial { get; init; }
    public bool IsActive { get; init; }
    public int EmployeeCount { get; init; }
}

public record PositionWriteRequest
{
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal? MinimumRate { get; init; }
    public decimal? MaximumRate { get; init; }
    public bool IsManagerial { get; init; }
    public bool IsActive { get; init; } = true;
}

public record WorkScheduleDayDto
{
    public DayOfWeek DayOfWeek { get; init; }
    public bool IsRestDay { get; init; }
    public TimeOnly? StartTime { get; init; }
    public TimeOnly? EndTime { get; init; }
    public int BreakMinutes { get; init; }
}

public record WorkScheduleDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal StandardHoursPerDay { get; init; }
    public int GracePeriodMinutes { get; init; }
    public bool IsFlexible { get; init; }
    public bool IsActive { get; init; }
    public int EmployeeCount { get; init; }
    public IReadOnlyCollection<WorkScheduleDayDto> Days { get; init; } = [];
}

public class DepartmentWriteRequestValidator : AbstractValidator<DepartmentWriteRequest>
{
    public DepartmentWriteRequestValidator()
    {
        RuleFor(d => d.Code)
            .NotEmpty().WithMessage("Enter a code.")
            .MaximumLength(20)
            .Matches("^[A-Za-z0-9-]+$")
            .WithMessage("Use letters, numbers and hyphens only.");

        RuleFor(d => d.Name).NotEmpty().WithMessage("Enter a name.").MaximumLength(120);
        RuleFor(d => d.Description).MaximumLength(1000);
        RuleFor(d => d.CostCenter).MaximumLength(50);
    }
}

public class PositionWriteRequestValidator : AbstractValidator<PositionWriteRequest>
{
    public PositionWriteRequestValidator()
    {
        RuleFor(p => p.Code)
            .NotEmpty().WithMessage("Enter a code.")
            .MaximumLength(20)
            .Matches("^[A-Za-z0-9-]+$")
            .WithMessage("Use letters, numbers and hyphens only.");

        RuleFor(p => p.Title).NotEmpty().WithMessage("Enter a title.").MaximumLength(120);
        RuleFor(p => p.Description).MaximumLength(1000);

        RuleFor(p => p.MaximumRate)
            .GreaterThanOrEqualTo(p => p.MinimumRate!.Value)
            .WithMessage("The maximum rate cannot be below the minimum.")
            .When(p => p.MinimumRate.HasValue && p.MaximumRate.HasValue);
    }
}
