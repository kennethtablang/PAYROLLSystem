namespace PAYROLLSystem.Server.Domain.Enums;

public enum Sex
{
    Male = 1,
    Female = 2
}

public enum CivilStatus
{
    Single = 1,
    Married = 2,
    Widowed = 3,
    Separated = 4,
    Divorced = 5
}

public enum EmploymentStatus
{
    Probationary = 1,
    Regular = 2,
    Contractual = 3,
    ProjectBased = 4,
    PartTime = 5,
    Seasonal = 6,
    Consultant = 7
}

/// <summary>How the employee's base rate is expressed.</summary>
public enum PayType
{
    Monthly = 1,
    Daily = 2,
    Hourly = 3
}

public enum PayFrequency
{
    Monthly = 1,
    SemiMonthly = 2,
    Weekly = 3,
    Daily = 4
}
