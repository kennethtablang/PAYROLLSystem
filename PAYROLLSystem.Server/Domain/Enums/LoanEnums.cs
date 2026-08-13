namespace PAYROLLSystem.Server.Domain.Enums;

public enum LoanType
{
    SssSalaryLoan = 1,
    SssCalamityLoan = 2,
    PagIbigMultiPurposeLoan = 3,
    PagIbigCalamityLoan = 4,
    PagIbigHousingLoan = 5,
    CompanyLoan = 6,
    CashAdvance = 7
}

public enum LoanStatus
{
    Active = 1,
    FullyPaid = 2,
    OnHold = 3,
    Cancelled = 4,
    WrittenOff = 5
}
