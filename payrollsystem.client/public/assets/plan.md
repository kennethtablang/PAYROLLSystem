# Payroll Management System — Implementation Plan

**Project:** PAYROLLSystem
**Locale:** Philippines (DOLE / BIR / SSS / PhilHealth / Pag-IBIG)
**Written:** 2026-08-13
**Status:** In progress — **phases 0–4 built and verified, 5–9 remaining** (see §9)

> This document is kept current as the build proceeds. Where the implementation
> diverged from the original plan, the plan has been corrected to describe what was
> actually built, with the reason noted.

---

## 1. Goals & Scope

A web-based payroll system for a single Philippine company that handles the full cycle
from employee masterfile → daily time records → payroll computation → payslip → statutory
remittance reports.

### In scope (all four modules confirmed)

| Module | Contents |
|---|---|
| **Core payroll** | Employees, departments, positions, pay periods, payroll runs, payslip generation & viewing |
| **Auth & roles** | Login, JWT/cookie auth, roles: Admin, HR Manager, Payroll Officer, Employee (self-service) |
| **Attendance & leave** | Daily time records, overtime, undertime/late, night differential, holiday premiums, leave types, balances, requests & approvals |
| **Loans & reports** | SSS/Pag-IBIG/company loans with amortization, payroll register, remittance reports, BIR 2316/1601-C data, CSV & PDF export |

### Explicitly out of scope (v1)

- Multi-company / multi-branch tenancy (schema leaves room; UI does not expose it)
- Biometric device integration (CSV/Excel DTR import instead)
- Direct bank file transmission (we generate the bank disbursement file; sending is manual)
- Actual e-filing to BIR EFPS/eBIRForms (we produce the data + printable forms)

---

## 2. Tech Stack

Verified present on this machine:

| Layer | Choice | Version |
|---|---|---|
| Runtime | .NET SDK | 10.0.302 |
| Backend | ASP.NET Core Web API | net10.0 |
| ORM | EF Core (SQL Server provider) | 10.0.11 |
| EF tooling | `dotnet ef` | 10.0.11 |
| Database | SQL Server LocalDB | `(localdb)\MSSQLLocalDB` |
| Frontend | React + Vite | React 19.2, Vite 8.2 |
| Node | Node / npm | 24.12.0 / 11.6.2 |
| Tests | xUnit | 2.9.3 |

### Server packages — installed

| Package | Version | For |
|---|---|---|
| `Microsoft.EntityFrameworkCore.SqlServer` / `.Design` / `.Tools` | 10.0.11 | ORM and migrations |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 10.0.11 | Users, roles, password hashing |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.11 | Access-token validation |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | 10.0.11 | Database readiness probe (not in the original plan) |
| `Microsoft.AspNetCore.OpenApi` | 10.0.11 | API description |
| `FluentValidation.AspNetCore` | 11.3.1 | Request validation |
| `ClosedXML` | 0.105.1 | `.xlsx` DTR import; Excel report export in Phase 8 |
| `Serilog.AspNetCore` | 10.0.0 | Structured logging |

> **Security note:** the template shipped `Microsoft.AspNetCore.OpenApi` 10.0.10, which
> pulled `Microsoft.OpenApi` 2.0.0 — subject to a known high-severity advisory
> ([GHSA-v5pm-xwqc-g5wc](https://github.com/advisories/GHSA-v5pm-xwqc-g5wc)). Bumping to
> 10.0.11 pulls 2.7.5 and clears it. Do not downgrade.

**Still to add:** `QuestPDF` (payslip and report PDFs, Phase 6).

**Deliberately not used:** `FluentAssertions`. Version 8 onward requires a **paid
commercial licence** for non-open-source use, which this project would need. The test
project uses xUnit's own assertions and has no extra dependencies.

### Client packages — installed

| Package | Version | Status |
|---|---|---|
| `react-router` | 8.3 | In use — routing |
| `@tanstack/react-query` | 5.101 | In use — all server state |
| `tailwindcss` + `@tailwindcss/vite` | 4.3 | In use — styling |
| `lucide-react` | 1.31 | In use — icons |
| `@fontsource/ibm-plex-sans` / `-mono` | 5.3 | In use — self-hosted fonts, no CDN (not in the original plan) |
| `react-hook-form`, `zod`, `@hookform/resolvers` | 7.85 / 4.4 / 5.7 | **Installed, not used** |
| `date-fns` | 4.4 | **Installed, not used** |

`recharts` was listed in the original plan but never installed; it is only needed for the
Phase 9 dashboard.

> **Divergence worth a decision.** Forms were built with plain `useState` and validated
> server-side by FluentValidation, with errors mapped back onto fields from
> `ValidationProblemDetails`. That works and is proven end to end, so `react-hook-form`
> and `zod` were never wired in. Either adopt them in a later phase or drop the four
> unused packages — leaving them installed but idle is the worst of both.

---

## 3. Solution Structure

Keep the existing two-project solution (`PAYROLLSystem.slnx`). The server becomes a
**modular monolith** organised by folder — no extra class libraries, which keeps the
build simple and the VS F5 experience intact.

```
PAYROLLSystem/
├─ PAYROLLSystem.Server/
│  ├─ Domain/
│  │  ├─ Entities/           # POCOs: Employee, Payslip, AttendanceRecord, …
│  │  └─ Enums/              # PayFrequency, DayType, PayrollRunStatus, …
│  ├─ Data/
│  │  ├─ PayrollDbContext.cs
│  │  ├─ Configurations/     # IEntityTypeConfiguration<T> per entity
│  │  ├─ Seed/               # statutory tables, roles, holidays, demo data
│  │  └─ Migrations/
│  ├─ Features/              # vertical slices
│  │  ├─ Auth/
│  │  ├─ Employees/
│  │  ├─ Attendance/
│  │  ├─ Leave/
│  │  ├─ Loans/
│  │  ├─ Payroll/
│  │  │  ├─ Engine/          # ← the calculation core
│  │  │  └─ Statutory/       # SSS, PhilHealth, Pag-IBIG, BIR calculators
│  │  └─ Reports/
│  ├─ Common/                # results, exceptions, paging, auditing, extensions
│  ├─ Program.cs
│  └─ appsettings.json
├─ PAYROLLSystem.Tests/       # NEW — xUnit, focused on the payroll engine
└─ payrollsystem.client/
   └─ src/
      ├─ api/                # typed fetch client + react-query hooks
      ├─ components/         # shared UI primitives
      ├─ features/           # mirrors server features
      ├─ layouts/
      ├─ routes/
      ├─ lib/                # formatters, currency, date utils
      └─ App.jsx
```

Each `Features/X` folder holds its controller, DTOs, validators and service —
so one concern lives in one place.

---

## 4. Domain Model

### 4.1 Entity relationship overview

```mermaid
erDiagram
    Department  ||--o{ Employee : has
    Position    ||--o{ Employee : has
    Employee    ||--o| AppUser : "self-service login"
    Employee    ||--o{ AttendanceRecord : logs
    Employee    ||--o{ LeaveRequest : files
    Employee    ||--o{ LeaveBalance : holds
    Employee    ||--o{ Loan : owes
    Employee    ||--o{ EmployeeAllowance : receives
    Employee    ||--o{ EmployeeDeduction : incurs
    Employee    ||--o{ Payslip : receives
    WorkSchedule||--o{ Employee : "assigned to"
    PayPeriod   ||--o{ PayrollRun : "processed in"
    PayrollRun  ||--o{ Payslip : produces
    Payslip     ||--o{ PayslipLine : "breaks down into"
    Payslip     ||--o{ LoanPayment : amortises
    Loan        ||--o{ LoanPayment : "paid by"
    LeaveType   ||--o{ LeaveRequest : categorises
    LeaveType   ||--o{ LeaveBalance : categorises
```

### 4.2 Key entities

**Employee** — the masterfile.
`EmployeeNo`, name parts, birth date, sex, civil status, contact, address,
`HireDate`, `RegularizationDate`, `SeparationDate`, `EmploymentStatus`
(Probationary / Regular / Contractual / ProjectBased / PartTime),
`DepartmentId`, `PositionId`, `WorkScheduleId`,
`PayType` (Monthly / Daily / Hourly), `BaseRate`, `PayFrequency`,
government IDs (`Tin`, `SssNumber`, `PhilHealthNumber`, `PagIbigNumber`),
`TaxStatus`, `IsMinimumWageEarner`, bank details, `AppUserId?`.

> `IsMinimumWageEarner` matters: MWEs are exempt from income tax on basic pay,
> holiday pay, OT, night differential and hazard pay.

**AttendanceRecord** — one row per employee per day.
`Date`, `TimeIn`, `TimeOut`, break times, computed `RegularHours`, `LateMinutes`,
`UndertimeMinutes`, `NightDiffHours`, `OvertimeHours` (only counted once approved),
`DayType` (Regular / RestDay / RegularHoliday / SpecialNonWorking / SpecialWorking),
`Status` (Present / Absent / OnLeave / Holiday / RestDay), `Source` (Manual / Import / Biometric).

**PayPeriod** — `Code` (e.g. `2026-08-B`), `StartDate`, `EndDate`, `PayDate`,
`Frequency` (SemiMonthly default, also Monthly / Weekly), `Status` (Open / Processing / Closed).

**PayrollRun** — `PayPeriodId`, `RunType` (Regular / ThirteenthMonth / FinalPay / Adjustment),
`Status` (Draft → Calculated → Approved → Posted → Paid, plus Cancelled),
`ProcessedBy`, `ApprovedBy`, timestamps. A run is **recomputable while Draft/Calculated**
and **immutable once Approved**.

**Payslip** — header totals *plus a snapshot* of the rates used
(`BaseRateSnapshot`, `DailyRate`, `HourlyRate`, `MonthlySalaryCredit`) so a reprint years
later reproduces the original figures even after the employee's rate changes.

**PayslipLine** — the itemised breakdown. This is the single most important table for
auditability:

| Field | Purpose |
|---|---|
| `Category` | Earning / Deduction / EmployerContribution / Informational |
| `Code` | `BASIC`, `OT_REG`, `ND`, `HOL_REG`, `SSS_EE`, `PHIC_EE`, `HDMF_EE`, `WTAX`, `LATE`, `LOAN_SSS`, … |
| `Description`, `Quantity`, `Rate`, `Amount` | human-readable computation |
| `IsTaxable` | drives the withholding-tax base |
| `SortOrder` | payslip layout |

Employer-side contributions are stored as `EmployerContribution` lines — they never touch
net pay but are required for remittance reports.

**Statutory tables** — all four are *effective-dated* rows in the database, never
constants in code:
`SssContributionBracket`, `PhilHealthRate`, `PagIbigRate`, `WithholdingTaxBracket`.
Each carries `EffectiveFrom` / `EffectiveTo`, so a rate change is a data edit plus a new
row — historical runs stay correct.

---

## 5. Payroll Calculation Engine

The heart of the system. Lives in `Features/Payroll/Engine`, is **pure** (no DB calls
inside the calculators — data is loaded up front into a context object) and is the primary
target of unit tests.

### 5.1 Pipeline

```
PayrollRunService.Calculate(payPeriodId)
  │
  ├─ 1. Load context      employees, DTRs, holidays, leave, loans,
  │                        allowances, statutory tables effective on PayDate
  │
  ├─ 2. For each employee ──────────────────────────────────────────┐
  │     a. RateResolver          monthly → daily → hourly           │
  │     b. EarningsCalculator    basic, OT, ND, holiday, rest day   │
  │     c. AllowanceCalculator   taxable vs. de-minimis split       │
  │     d. AbsenceCalculator     late, undertime, absent, unpaid    │
  │     e. StatutoryCalculator   SSS, PhilHealth, Pag-IBIG (EE+ER)  │
  │     f. TaxCalculator         taxable base → BIR withholding     │
  │     g. LoanCalculator        amortisation due this period       │
  │     h. OtherDeductions       company loans, adjustments         │
  │     i. Assemble Payslip + PayslipLines                          │
  │◄────────────────────────────────────────────────────────────────┘
  │
  └─ 3. Persist run totals, set Status = Calculated
```

### 5.2 Rate derivation

Configurable in company settings; defaults follow common DOLE practice:

- `DailyRate = MonthlyRate × 12 ÷ FactorDays` (factor default **313**; alternatives 261, 365, 393.5)
- `HourlyRate = DailyRate ÷ 8`

### 5.3 Premium pay matrix (DOLE)

| Condition | Multiplier of hourly rate |
|---|---|
| Ordinary day, overtime | 1.25 |
| Night differential (22:00–06:00) | +0.10 on the applicable rate |
| Rest day / special non-working day | 1.30 |
| Rest day OT | 1.69 |
| Special non-working, falling on rest day | 1.50 |
| Regular holiday | 2.00 |
| Regular holiday OT | 2.60 |
| Regular holiday on rest day | 2.60 |
| Regular holiday on rest day, OT | 3.38 |

All multipliers live in a **`PremiumRate` config table**, not in code.

### 5.4 Statutory contributions

Seeded with the schedules below and **flagged for verification against the current
circulars before go-live** — these change by circular, sometimes mid-year.

| Contribution | Basis | Employee | Employer | Notes |
|---|---|---|---|---|
| **SSS** | Monthly Salary Credit bracket (₱5,000 floor – ₱35,000 ceiling) | 5.0% of MSC | 10.0% of MSC | Total 15%. Plus EC (employer-only, ₱10/₱30). MSC above ₱20,000 splits into regular SS + **WISP** — both stored as separate lines. |
| **PhilHealth** | Monthly basic salary, floor ₱10,000 / ceiling ₱100,000 | half of premium | half of premium | Premium rate held in `PhilHealthRate` (5.0% seeded) |
| **Pag-IBIG** | Monthly compensation, capped at ₱10,000 fund salary | 1% if ≤ ₱1,500, else 2% | 2% | Effective max ₱200 / ₱200 |

**Semi-monthly handling:** contributions are computed on the *monthly* basis, then applied
per the company's configured strategy — `DeductOnSecondPayrollOnly` (default),
`SplitEvenly`, or `DeductOnFirstPayrollOnly`.

### 5.5 Withholding tax (BIR, TRAIN — RA 10963)

Annual brackets effective 2023 onward, seeded into `WithholdingTaxBracket`:

| Annual taxable income | Tax |
|---|---|
| ≤ ₱250,000 | 0 |
| ₱250,000 – ₱400,000 | 15% of excess over ₱250,000 |
| ₱400,000 – ₱800,000 | ₱22,500 + 20% of excess over ₱400,000 |
| ₱800,000 – ₱2,000,000 | ₱102,500 + 25% of excess over ₱800,000 |
| ₱2,000,000 – ₱8,000,000 | ₱402,500 + 30% of excess over ₱2,000,000 |
| > ₱8,000,000 | ₱2,202,500 + 35% of excess over ₱8,000,000 |

Per-period tables (daily / weekly / semi-monthly / monthly, RR 11-2018 Annex E) are stored
as their own effective-dated bracket set keyed by `PayFrequency`.

**Taxable base** = gross taxable earnings − (SSS + PhilHealth + Pag-IBIG employee share)
− de-minimis benefits within limits − the ₱90,000 exclusion applied to 13th month +
other benefits.

MWE flag short-circuits tax on basic, holiday, OT, ND and hazard pay.

### 5.6 13th month pay (PD 851)

`total basic salary earned during the calendar year ÷ 12`, excluding OT/ND/allowances and
unpaid-absence periods. Generated by a dedicated `RunType = ThirteenthMonth` run,
payable on or before 24 December. The amount is tested against the running ₱90,000
benefits exclusion; any excess is added to the taxable base.

### 5.7 Rounding & money

All money is `decimal(18,4)` in the database, computed at 4 dp, and rounded
**half-away-from-zero to 2 dp only at the payslip-line level**. Header totals are the sum
of rounded lines, so a payslip always adds up exactly.

---

## 6. API Surface

All routes under `/api`, versioned as `/api/v1`. Standard response envelope with
`ProblemDetails` for errors, cursor/offset paging for lists.

| Area | Endpoints |
|---|---|
| **Auth** | `POST /auth/login`, `POST /auth/refresh`, `POST /auth/logout`, `GET /auth/me`, `POST /auth/change-password` |
| **Employees** | `GET/POST /employees`, `GET/PUT/DELETE /employees/{id}`, `POST /employees/{id}/separate`, `GET /employees/{id}/payslips` |
| **Org** | CRUD `/departments`, `/positions`, `/work-schedules`, `/holidays` |
| **Attendance** | `GET/POST /attendance`, `PUT /attendance/{id}`, `POST /attendance/import`, `GET /attendance/summary`, `POST /overtime-requests`, `POST /overtime-requests/{id}/approve` |
| **Leave** | CRUD `/leave-types`, `GET /leave-balances`, `POST /leave-requests`, `POST /leave-requests/{id}/approve|reject`, `POST /leave-balances/accrue` |
| **Loans** | `GET/POST /loans`, `GET /loans/{id}/schedule`, `POST /loans/{id}/adjust`, `POST /loans/{id}/close` |
| **Payroll** | `GET/POST /pay-periods`, `POST /payroll-runs`, `POST /payroll-runs/{id}/calculate`, `.../approve`, `.../post`, `.../cancel`, `GET /payroll-runs/{id}/payslips`, `GET /payslips/{id}`, `GET /payslips/{id}/pdf` |
| **Config** | `GET/PUT /settings/company`, `/settings/payroll`, effective-dated `/statutory/sss|philhealth|pagibig|withholding-tax` |
| **Reports** | `/reports/payroll-register`, `/reports/sss-remittance` (R-3/R-5), `/reports/philhealth-rf1`, `/reports/pagibig-mcrf`, `/reports/alphalist`, `/reports/bir-2316`, `/reports/bank-disbursement`, each with `?format=json|csv|xlsx|pdf` |

The Vite dev proxy rule changes from `^/weatherforecast` to `^/api`.

---

## 7. Authentication & Authorisation

- **ASP.NET Core Identity** with `Guid` keys, backed by the same `PayrollDbContext`.
- **JWT access token (15 min) + refresh token (7 d, rotating, stored hashed)**.
  Refresh token in an `HttpOnly` `SameSite=Strict` cookie; access token in memory on the
  client. No tokens in `localStorage`.
- **Roles**

  | Role | Capability |
  |---|---|
  | `Admin` | Everything, including user management and statutory table edits |
  | `HRManager` | Employees, attendance, leave, approvals; read-only on payroll |
  | `PayrollOfficer` | Pay periods, payroll runs, loans, reports; read-only on employees |
  | `Employee` | Own payslips, own DTR, file leave/OT requests only |

- **Row-level guard:** an `Employee`-role principal is resolved to its `EmployeeId` in an
  authorisation handler; every self-service query is filtered by it server-side. The client
  never sends its own employee id as a trusted parameter.
- **Approval separation:** the user who calculates a payroll run cannot be the user who
  approves it (configurable, on by default).
- **Audit log:** every mutation on Employee, Payslip, PayrollRun, Loan and statutory tables
  writes actor, timestamp, entity, before/after JSON via an EF Core `SaveChanges` interceptor.
- Password policy, lockout after 5 failed attempts, and rate limiting on `/auth/login`.

---

## 8. Frontend Architecture

**Routing** (React Router v7, role-gated):

```
/login
/                       dashboard
/employees              list · /employees/new · /employees/:id
/attendance             DTR grid · /attendance/import
/leave                  requests · /leave/balances · /leave/types
/loans                  list · /loans/:id
/payroll                pay periods · /payroll/runs/:id · /payroll/payslips/:id
/reports                report picker + preview
/settings               company · payroll rules · statutory tables · users
/me                     self-service: my payslips, my DTR, my leave
```

**Patterns**
- One `api/client.js` wrapping `fetch` with auth header injection + 401 refresh retry.
- `@tanstack/react-query` for every server read; mutations invalidate by key.
- `react-hook-form` + `zod` schemas mirrored from server validators.
- A `<Money />` component so peso formatting (`₱1,234.56`) is consistent everywhere.
- The payroll run screen is the centrepiece: employee grid with live totals, a per-employee
  drilldown showing every `PayslipLine` with its quantity × rate, and a state banner
  (Draft → Calculated → Approved → Posted) driving which actions are enabled.

**Styling:** Tailwind v4 via `@tailwindcss/vite`, a small hand-built component layer
(button, input, table, dialog, badge). Dense, data-first layout — this is an internal tool,
so legibility and keyboard flow beat decoration.

---

## 9. Build Phases

Status legend: ✅ done and verified · 🟡 partly built, gaps named · ⬜ not started

| ✔ | Phase | Deliverable | Verification |
|---|---|---|---|
| ✅ | **0. Foundation** | Strip weather sample, add packages, `PayrollDbContext`, connection string, Serilog, CORS/proxy → `/api`, health endpoint | `dotnet build`, app starts, `/api/health` returns 200 |
| ✅ | **1. Domain & DB** | All entities + configurations, initial migration, statutory seed data, PH holiday seed, demo employees | `dotnet ef database update` creates the DB; seed rows verified by query |
| ✅ | **2. Auth** | Identity, JWT + refresh, roles, seeded admin, login screen, protected routes, `/me` | Login as each role; unauthorised routes return 403 |
| ✅ | **3. Employees & org** | Employee CRUD + departments/positions/schedules, list with search/filter/paging, employee form | Full create→edit→separate cycle through the UI |
| ✅ | **4. Attendance & leave** | DTR entry + Excel/CSV import, OT requests, holiday calendar, leave types/balances/requests with approval flow | Import a sample DTR; file and approve a leave request |
| ⬜ | **5. Payroll engine** | Calculators, statutory + tax modules, pipeline, **unit tests first** | xUnit suite green against hand-computed reference payslips |
| ⬜ | **6. Payroll runs & payslips** | Pay periods, run lifecycle, payslip generation, run screen + drilldown, PDF payslip | End-to-end run for the demo company; totals reconcile |
| ⬜ | **7. Loans** | Loan setup, amortisation schedule, automatic deduction inside a run, ledger | Loan balance decrements correctly across consecutive runs |
| ⬜ | **8. Reports** | Payroll register, remittance reports, alphalist, BIR 2316, bank file, CSV/XLSX/PDF export | Each report matches the payroll register totals |
| ⬜ | **9. Hardening** | Audit log, validation sweep, error handling, empty/loading states, dashboard, seed reset script | Manual pass over every screen; review of the security checklist |

Phase 5 is deliberately **test-first** — the engine is where a bug costs real money, and
hand-verified reference payslips are the only reliable way to prove it right.

### 9.1 Outstanding gaps in completed phases

None. The two Phase 4 gaps recorded here — the DTR import and the holiday calendar
UI — were closed on 2026-08-13.

**The DTR import** was built format-agnostic rather than waiting on a sample file. It
reads `.csv`, `.tsv`, `.txt` and `.xlsx`, detects columns from the headers against a
list of aliases used by common biometric exports, and understands both layouts: one row
per employee-day with in/out columns, and one row per punch (grouped into days, with
four punches read as in / break out / break in / out). Columns can be overridden per
request when detection fails.

Two safeguards are worth knowing about:

- **Import previews by default.** Nothing is written until `dryRun=false`. A mis-mapped
  column would otherwise overwrite a month of punches with no way back.
- **Ambiguous dates are refused.** The parser scans every date in the file: a value above
  12 in either position settles day-first versus month-first. When *nothing* settles it,
  a commit is rejected with a 409 and the file must be previewed and confirmed first —
  reading `03/04` the wrong way moves a day's pay into a different month.

**Known limitation:** punch-log files assign each punch to the calendar date it carries,
so a shift crossing midnight arrives as two part-days. Those need correcting after
import, or a daily-layout file instead. Single-punch days are reported as issues for
exactly this reason.

**Employee matching is by employee number only.** If your biometric device uses its own
internal user IDs, either align them with the employee numbers or a `BiometricId` field
needs adding to `Employee` — a small migration, not yet done. Unmatched keys are always
reported, never guessed at.

### 9.2 How the completed phases were actually verified

The Chrome extension was not connected during any phase, so **no screen has been
visually inspected**. Every UI claim rests on: ESLint clean, production build succeeds,
all modules transform without error, and the underlying API returning correct data —
verified by direct HTTP calls. The create→edit→separate cycle in Phase 3 and the
attendance and leave flows in Phase 4 were exercised through the API, not through the
screens. A visual pass is outstanding for all five phases.

Test coverage brought forward: the xUnit project was created in Phase 4 rather than
Phase 5, because `AttendanceCalculator` produces the hour figures the engine multiplies
by money. **37 tests, all passing** — 15 covering the hours calculator, 22 covering the
DTR import parser and delimited-text reader.

---

## 10. Testing

- **`PAYROLLSystem.Tests` (xUnit)** — the engine gets the bulk of the coverage:
  - Rate derivation across monthly / daily / hourly employees
  - Every cell of the premium-pay matrix
  - SSS bracket boundaries (floor, ceiling, WISP threshold)
  - PhilHealth floor & ceiling clamping
  - Pag-IBIG's ₱1,500 rate switch and ₱10,000 cap
  - Tax bracket boundaries, the ₱90,000 exclusion, MWE exemption
  - 13th month with mid-year hire and unpaid leave
  - Loan amortisation, including a final short payment
  - Golden-file test: a full reference payslip computed by hand, asserted line by line
- **Integration tests** on the run lifecycle using EF Core against a test LocalDB.
- Manual UAT script per phase, in `docs/uat/`.

---

## 11. Risks & Open Questions

**Risks**

1. **Statutory rates drift.** Seeded values reflect the schedules known at authoring time.
   Every rate is effective-dated data, but the seeds **must be reconciled against the
   current SSS / PhilHealth / HDMF / BIR circulars before any real payroll is run.**
   This is the single largest correctness risk in the project.
2. **Rounding disputes.** The line-level rounding rule (§5.7) is a deliberate choice;
   if your existing payroll rounds differently, we should match it before parallel runs.
3. **Immutability vs. corrections.** Approved runs are locked; corrections go through an
   `Adjustment` run. This is the right control, but it needs to match how your team
   actually handles a late DTR correction.

**Open questions — needed before or during the phases noted**

| # | Question | Needed by | Status |
|---|---|---|---|
| 1 | Pay frequency: semi-monthly (1–15, 16–EOM) assumed. Confirm? | Phase 1 | Built on the assumption. Stored in `PayrollSettings`, changeable without code. |
| 2 | Working-days factor: 313 assumed. Confirm (261 / 365 / 393.5)? | Phase 1 | Built on the assumption. Stored in `PayrollSettings`. **Confirm before Phase 5** — it scales every daily and hourly rate. |
| 3 | When are monthly contributions deducted on a semi-monthly cycle — second payroll only? | Phase 5 | Defaulted to `SecondPayrollOnly`. **Now due.** |
| 4 | Approximate headcount and number of departments? (Drives paging/perf choices) | Phase 3 | Not asked. Paging defaults to 25/page, capped at 200 — fine to a few thousand employees. |
| 5 | Is there an existing biometric/DTR export format to import? A sample file would help. | Phase 4 | No longer blocking — the import auto-detects columns and both common layouts (§9.1). A sample file is still worth testing against, especially if the device uses its own user IDs rather than employee numbers. |
| 6 | Which bank, for the disbursement file layout? | Phase 8 | Open. |
| 7 | Company de-minimis benefits (rice, meal, clothing allowance) and their amounts? | Phase 5 | Seeded at the BIR statutory caps. **Now due** — confirm your actual amounts. |
| 8 | Leave policy: SIL only (5 days), or separate VL/SL with carry-over rules? | Phase 4 | Seeded SIL at 5 days; VL and SL exist with a 0-day default so they credit nothing until you set a policy. |

---

## 12. Immediate Next Step

**Phases 0–4 are complete.**

Next is **Phase 5 — the payroll engine**, the highest-stakes code in the project and the
reason the test project already exists. Before it starts, three things would change what
gets built rather than merely how:

1. **Confirm the working-days factor (open question 2).** 313 is assumed. It divides into
   every daily and hourly rate, so getting it wrong scales every premium, overtime and
   absence figure in the system.
2. **Confirm the contribution schedule (question 3).** Currently deducting monthly SSS,
   PhilHealth and Pag-IBIG on the second payroll of each month.
3. **Confirm your de-minimis amounts (question 7).** Seeded at the BIR caps, which is the
   legal maximum, not necessarily what this company pays.

One item is worth closing independently of Phase 5:

- **A visual pass over the five phases of UI already built** (§9.2). Nothing has been seen.

---

*Status last updated: 2026-08-13, after Phase 4 including the DTR import and holiday calendar.*
