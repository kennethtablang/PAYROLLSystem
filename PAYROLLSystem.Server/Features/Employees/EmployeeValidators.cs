using FluentValidation;
using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Features.Employees;

public class EmployeeWriteRequestValidator : AbstractValidator<EmployeeWriteRequest>
{
    public EmployeeWriteRequestValidator(TimeProvider clock)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().DateTime);

        RuleFor(e => e.FirstName)
            .NotEmpty().WithMessage("Enter a first name.")
            .MaximumLength(80);

        RuleFor(e => e.LastName)
            .NotEmpty().WithMessage("Enter a last name.")
            .MaximumLength(80);

        RuleFor(e => e.MiddleName).MaximumLength(80);
        RuleFor(e => e.Suffix).MaximumLength(20);

        RuleFor(e => e.Email)
            .EmailAddress().WithMessage("Enter a valid email address.")
            .MaximumLength(200)
            .When(e => !string.IsNullOrWhiteSpace(e.Email));

        RuleFor(e => e.HireDate)
            .NotEqual(default(DateOnly)).WithMessage("Enter a hire date.")
            .LessThanOrEqualTo(today.AddYears(1))
            .WithMessage("A hire date more than a year out is probably a typo.");

        RuleFor(e => e.BirthDate)
            .LessThan(today.AddYears(-15))
            .WithMessage("The employee must be at least 15 years old (Labor Code, Art. 139).")
            .When(e => e.BirthDate.HasValue);

        RuleFor(e => e.RegularizationDate)
            .GreaterThanOrEqualTo(e => e.HireDate)
            .WithMessage("Regularization cannot precede the hire date.")
            .When(e => e.RegularizationDate.HasValue);

        RuleFor(e => e.BaseRate)
            .GreaterThan(0).WithMessage("Enter a base rate above zero.")
            .LessThanOrEqualTo(10_000_000m);

        // A monthly figure entered against a daily pay type (or the reverse) is the
        // single easiest way to get someone's pay badly wrong, so both are bounded.
        RuleFor(e => e.BaseRate)
            .LessThanOrEqualTo(50_000m)
            .WithMessage("That looks like a monthly figure. Daily rates are usually under ₱50,000.")
            .When(e => e.PayType == PayType.Daily);

        RuleFor(e => e.BaseRate)
            .LessThanOrEqualTo(10_000m)
            .WithMessage("That looks like a daily or monthly figure. Hourly rates are usually under ₱10,000.")
            .When(e => e.PayType == PayType.Hourly);

        RuleFor(e => e.BaseRate)
            .GreaterThanOrEqualTo(1_000m)
            .WithMessage("That looks like a daily figure. Monthly rates are usually above ₱1,000.")
            .When(e => e.PayType == PayType.Monthly);

        RuleFor(e => e.Tin)
            .Matches(@"^\d{3}-?\d{3}-?\d{3}(-?\d{3,5})?$")
            .WithMessage("A TIN is 9 digits, optionally followed by a branch code.")
            .When(e => !string.IsNullOrWhiteSpace(e.Tin));

        RuleFor(e => e.SssNumber)
            .Matches(@"^\d{2}-?\d{7}-?\d$")
            .WithMessage("An SSS number is 10 digits.")
            .When(e => !string.IsNullOrWhiteSpace(e.SssNumber));

        RuleFor(e => e.PhilHealthNumber)
            .Matches(@"^\d{2}-?\d{9}-?\d$")
            .WithMessage("A PhilHealth number is 12 digits.")
            .When(e => !string.IsNullOrWhiteSpace(e.PhilHealthNumber));

        RuleFor(e => e.PagIbigNumber)
            .Matches(@"^\d{4}-?\d{4}-?\d{4}$")
            .WithMessage("A Pag-IBIG MID number is 12 digits.")
            .When(e => !string.IsNullOrWhiteSpace(e.PagIbigNumber));

        RuleFor(e => e.EmploymentStatus)
            .IsInEnum();

        RuleFor(e => e.PayType).IsInEnum();
        RuleFor(e => e.PayFrequency).IsInEnum();
    }
}

public class SeparateEmployeeRequestValidator : AbstractValidator<SeparateEmployeeRequest>
{
    public SeparateEmployeeRequestValidator()
    {
        RuleFor(r => r.SeparationDate)
            .NotEqual(default(DateOnly)).WithMessage("Enter a separation date.");

        RuleFor(r => r.Reason)
            .NotEmpty().WithMessage("Record why the employee is leaving.")
            .MaximumLength(500);
    }
}
