import { useAuth } from '../auth/authContext';
import { Badge, Card } from '../components/ui';

/**
 * Placeholder until Phase 9 wires the real figures. It shows what the system can
 * do today rather than pretending to data it does not have yet.
 */
export default function DashboardPage() {
    const { user } = useAuth();

    const built = [
        ['Statutory tables', 'SSS, PhilHealth, Pag-IBIG and BIR schedules, effective-dated', 'ready'],
        ['Employee masterfile', 'Departments, positions, schedules and rates', 'ready'],
        ['Sign-in and roles', 'Admin, HR, payroll officer and employee self-service', 'ready']
    ];

    const next = [
        ['Employees', 'Create and maintain the masterfile', 'Phase 3'],
        ['Attendance and leave', 'Daily time records, overtime, leave balances', 'Phase 4'],
        ['Payroll engine', 'Premiums, contributions, withholding tax', 'Phase 5'],
        ['Payroll runs', 'Cutoffs, payslips and approval', 'Phase 6']
    ];

    return (
        <div className="max-w-4xl">
            <h1 className="text-xl font-semibold tracking-tight">
                {greeting()}, {user?.fullName?.split(' ')[0]}.
            </h1>
            <p className="mt-1.5 text-ink-70 text-[0.9375rem]">
                The system is being built in phases. Here is where it stands.
            </p>

            <div className="mt-6 grid gap-4 sm:grid-cols-2">
                <Card title="Working now">
                    <ul className="divide-y divide-line-soft">
                        {built.map(([name, detail]) => (
                            <li key={name} className="px-4 py-3">
                                <div className="flex items-center justify-between gap-3">
                                    <span className="text-sm font-medium">{name}</span>
                                    <Badge tone="good">Ready</Badge>
                                </div>
                                <p className="mt-0.5 text-[0.8125rem] text-ink-45">{detail}</p>
                            </li>
                        ))}
                    </ul>
                </Card>

                <Card title="Still to come">
                    <ul className="divide-y divide-line-soft">
                        {next.map(([name, detail, phase]) => (
                            <li key={name} className="px-4 py-3">
                                <div className="flex items-center justify-between gap-3">
                                    <span className="text-sm font-medium">{name}</span>
                                    <Badge>{phase}</Badge>
                                </div>
                                <p className="mt-0.5 text-[0.8125rem] text-ink-45">{detail}</p>
                            </li>
                        ))}
                    </ul>
                </Card>
            </div>
        </div>
    );
}

function greeting() {
    const hour = new Date().getHours();
    if (hour < 12) return 'Good morning';
    if (hour < 18) return 'Good afternoon';
    return 'Good evening';
}
