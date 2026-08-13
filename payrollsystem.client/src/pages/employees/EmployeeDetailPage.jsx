import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Pencil } from 'lucide-react';
import { employeesApi, humanize } from '../../api/employees';
import { ROLES, useAuth } from '../../auth/authContext';
import { Alert, Badge, Button, Card, Field, Input, Peso } from '../../components/ui';

export default function EmployeeDetailPage() {
    const { id } = useParams();
    const navigate = useNavigate();
    const queryClient = useQueryClient();
    const { hasRole } = useAuth();
    const canEdit = hasRole(ROLES.admin, ROLES.hr);

    const [separating, setSeparating] = useState(false);

    const { data: employee, isPending, error } = useQuery({
        queryKey: ['employee', id],
        queryFn: () => employeesApi.get(id)
    });

    const reinstate = useMutation({
        mutationFn: () => employeesApi.reinstate(id),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['employee', id] });
            queryClient.invalidateQueries({ queryKey: ['employees'] });
        }
    });

    if (isPending) return <p className="text-sm text-ink-45">Loading…</p>;
    if (error) return <Alert>{error.message}</Alert>;

    return (
        <div className="max-w-3xl space-y-4">
            <header className="flex flex-wrap items-start justify-between gap-3">
                <div className="flex items-center gap-3">
                    <button
                        onClick={() => navigate('/employees')}
                        className="grid h-8 w-8 place-items-center rounded-sm border border-line bg-white hover:bg-paper"
                        aria-label="Back to employees"
                    >
                        <ArrowLeft size={15} />
                    </button>
                    <div>
                        <h1 className="text-xl font-semibold tracking-tight flex items-center gap-2">
                            {employee.fullName}
                            {!employee.isActive && <Badge tone="neutral">Separated</Badge>}
                            {employee.isMinimumWageEarner && <Badge tone="info">Minimum wage</Badge>}
                        </h1>
                        <p className="mt-0.5 font-mono text-[0.8125rem] text-ink-45">
                            {employee.employeeNo}
                        </p>
                    </div>
                </div>

                {canEdit && (
                    <div className="flex gap-2">
                        <Button variant="secondary" onClick={() => navigate(`/employees/${id}/edit`)}>
                            <Pencil size={14} />
                            Edit
                        </Button>
                        {employee.isActive ? (
                            <Button variant="danger" onClick={() => setSeparating(true)}>
                                Separate
                            </Button>
                        ) : (
                            <Button variant="secondary" onClick={() => reinstate.mutate()}
                                disabled={reinstate.isPending}>
                                Reinstate
                            </Button>
                        )}
                    </div>
                )}
            </header>

            {!employee.isActive && (
                <Alert tone="warn" title={`Separated on ${employee.separationDate}`}>
                    {employee.separationReason}
                </Alert>
            )}

            {separating && (
                <SeparateForm
                    employee={employee}
                    onClose={() => setSeparating(false)}
                    onDone={() => {
                        setSeparating(false);
                        queryClient.invalidateQueries({ queryKey: ['employee', id] });
                        queryClient.invalidateQueries({ queryKey: ['employees'] });
                    }}
                />
            )}

            <div className="grid gap-4 sm:grid-cols-2">
                <Card title="Employment">
                    <Facts rows={[
                        ['Status', humanize(employee.employmentStatus)],
                        ['Department', employee.departmentName ?? '—'],
                        ['Position', employee.positionTitle ?? '—'],
                        ['Schedule', employee.workScheduleName ?? '—'],
                        ['Hired', employee.hireDate],
                        ['Regularized', employee.regularizationDate ?? '—']
                    ]} />
                </Card>

                <Card title="Compensation">
                    <Facts rows={[
                        ['Pay type', humanize(employee.payType)],
                        ['Frequency', humanize(employee.payFrequency)],
                        ['Base rate', <Peso key="rate" value={employee.baseRate} />],
                        ['SSS', employee.isExemptFromSss ? 'Exempt' : 'Contributing'],
                        ['PhilHealth', employee.isExemptFromPhilHealth ? 'Exempt' : 'Contributing'],
                        ['Pag-IBIG', employee.isExemptFromPagIbig ? 'Exempt' : 'Contributing']
                    ]} />
                </Card>

                <Card title="Government identifiers">
                    <Facts mono rows={[
                        ['TIN', employee.tin ?? '—'],
                        ['SSS', employee.sssNumber ?? '—'],
                        ['PhilHealth', employee.philHealthNumber ?? '—'],
                        ['Pag-IBIG', employee.pagIbigNumber ?? '—']
                    ]} />
                </Card>

                <Card title="Contact and payout">
                    <Facts rows={[
                        ['Email', employee.email ?? '—'],
                        ['Mobile', employee.mobileNumber ?? '—'],
                        ['City', employee.city ?? '—'],
                        ['Bank', employee.bankName ?? '—'],
                        ['Account', employee.bankAccountNumber ?? '—'],
                        ['Self-service login', employee.hasLogin ? 'Yes' : 'None']
                    ]} />
                </Card>
            </div>
        </div>
    );
}

function Facts({ rows, mono = false }) {
    return (
        <dl className="divide-y divide-line-soft">
            {rows.map(([term, value]) => (
                <div key={term} className="flex items-baseline justify-between gap-4 px-4 py-2">
                    <dt className="text-[0.8125rem] text-ink-45 shrink-0">{term}</dt>
                    <dd className={'text-sm text-right ' + (mono ? 'font-mono text-[0.8125rem]' : '')}>
                        {value}
                    </dd>
                </div>
            ))}
        </dl>
    );
}

function SeparateForm({ employee, onClose, onDone }) {
    const [separationDate, setSeparationDate] = useState('');
    const [reason, setReason] = useState('');
    const [error, setError] = useState(null);

    const separate = useMutation({
        mutationFn: () => employeesApi.separate(employee.id, { separationDate, reason }),
        onSuccess: onDone,
        onError: mutationError => setError(mutationError.message)
    });

    return (
        <Card title={`Separate ${employee.fullName}`}>
            <div className="p-4 space-y-4">
                <Alert tone="warn">
                    The employee stays on file and keeps every payslip. Their login is
                    deactivated and they stop appearing in payroll runs after this date.
                </Alert>

                {error && <Alert>{error}</Alert>}

                <div className="grid gap-4 sm:grid-cols-2">
                    <Field label="Last day">
                        <Input type="date" value={separationDate}
                            onChange={event => setSeparationDate(event.target.value)} required />
                    </Field>
                    <Field label="Reason">
                        <Input value={reason} onChange={event => setReason(event.target.value)}
                            placeholder="Resignation, end of contract, …" required />
                    </Field>
                </div>

                <div className="flex gap-2">
                    <Button variant="danger" onClick={() => separate.mutate()}
                        disabled={separate.isPending || !separationDate || !reason}>
                        {separate.isPending ? 'Separating…' : 'Separate employee'}
                    </Button>
                    <Button variant="secondary" onClick={onClose}>Cancel</Button>
                </div>
            </div>
        </Card>
    );
}
