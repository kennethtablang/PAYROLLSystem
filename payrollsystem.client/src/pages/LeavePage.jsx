import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Check, Plus, X } from 'lucide-react';
import { STATUS_TONES, leaveApi } from '../api/attendance';
import { ROLES, useAuth } from '../auth/authContext';
import DataTable from '../components/DataTable';
import { Alert, Badge, Button, Card, Field, Input } from '../components/ui';

export default function LeavePage() {
    const { hasRole, user } = useAuth();
    const canApprove = hasRole(ROLES.admin, ROLES.hr);

    const [tab, setTab] = useState(canApprove ? 'pending' : 'mine');
    const [error, setError] = useState(null);

    const tabs = [
        ...(canApprove ? [{ key: 'pending', label: 'Awaiting decision' }] : []),
        { key: 'mine', label: canApprove ? 'All requests' : 'My requests' },
        { key: 'balances', label: 'Balances' }
    ];

    return (
        <div className="space-y-4">
            <header className="flex flex-wrap items-center justify-between gap-3">
                <div>
                    <h1 className="text-xl font-semibold tracking-tight">Leave</h1>
                    <p className="mt-0.5 text-[0.8125rem] text-ink-45">
                        Rest days and holidays inside a leave span cost no credits.
                    </p>
                </div>
                {user?.employeeId && <FileLeaveButton onError={setError} />}
            </header>

            <div className="flex gap-1 border-b border-line">
                {tabs.map(({ key, label }) => (
                    <button
                        key={key}
                        onClick={() => setTab(key)}
                        className={
                            'h-9 px-3 text-sm border-b-2 -mb-px transition-colors ' +
                            (tab === key
                                ? 'border-vault text-ink font-medium'
                                : 'border-transparent text-ink-45 hover:text-ink')
                        }
                    >
                        {label}
                    </button>
                ))}
            </div>

            {error && <Alert>{error}</Alert>}

            {tab === 'pending' && <Requests status="Pending" canApprove onError={setError} />}
            {tab === 'mine' && <Requests onError={setError} />}
            {tab === 'balances' && <Balances canApprove={canApprove} onError={setError} />}
        </div>
    );
}

function Requests({ status, canApprove = false, onError }) {
    const queryClient = useQueryClient();

    const { data, isPending } = useQuery({
        queryKey: ['leaveRequests', status ?? 'all'],
        queryFn: () => leaveApi.requests({ status })
    });

    const decide = useMutation({
        mutationFn: ({ id, approve }) => leaveApi.decide(id, { approve }),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['leaveRequests'] });
            queryClient.invalidateQueries({ queryKey: ['leaveBalances'] });
            onError(null);
        },
        onError: error => onError(error.message)
    });

    const cancel = useMutation({
        mutationFn: id => leaveApi.cancel(id),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['leaveRequests'] });
            queryClient.invalidateQueries({ queryKey: ['leaveBalances'] });
        },
        onError: error => onError(error.message)
    });

    return (
        <Card>
            <DataTable
                loading={isPending}
                rows={data}
                empty={status === 'Pending'
                    ? 'Nothing is waiting for a decision.'
                    : 'No leave requests yet.'}
                columns={[
                    { key: 'employeeName', header: 'Employee' },
                    {
                        key: 'leaveTypeCode', header: 'Type', nowrap: true,
                        render: r => (
                            <span className="flex items-center gap-1.5">
                                <span className="font-mono text-[0.8125rem]">{r.leaveTypeCode}</span>
                                {!r.isPaid && <Badge>Unpaid</Badge>}
                            </span>
                        )
                    },
                    {
                        key: 'dates', header: 'Dates', nowrap: true,
                        render: r => (
                            <span className="tabular-nums text-[0.8125rem]">
                                {r.startDate}{r.endDate !== r.startDate && ` → ${r.endDate}`}
                            </span>
                        )
                    },
                    {
                        key: 'days', header: 'Days', align: 'right', nowrap: true,
                        render: r => <span className="tabular-nums">{r.days}</span>
                    },
                    { key: 'reason', header: 'Reason', render: r => r.reason ?? '—' },
                    {
                        key: 'status', header: 'Status', nowrap: true,
                        render: r => <Badge tone={STATUS_TONES[r.status] ?? 'neutral'}>{r.status}</Badge>
                    },
                    {
                        key: 'actions', header: '', align: 'right', nowrap: true,
                        render: r => r.status !== 'Pending' ? null : (
                            <span className="flex justify-end gap-1">
                                {canApprove && (
                                    <>
                                        <IconButton tone="good" label="Approve"
                                            onClick={() => decide.mutate({ id: r.id, approve: true })}>
                                            <Check size={13} />
                                        </IconButton>
                                        <IconButton tone="bad" label="Reject"
                                            onClick={() => decide.mutate({ id: r.id, approve: false })}>
                                            <X size={13} />
                                        </IconButton>
                                    </>
                                )}
                                <button onClick={() => cancel.mutate(r.id)}
                                    className="h-7 px-2 rounded-sm text-[0.8125rem] border border-line text-ink-70 hover:bg-paper">
                                    Cancel
                                </button>
                            </span>
                        )
                    }
                ]}
            />
        </Card>
    );
}

function Balances({ canApprove, onError }) {
    const queryClient = useQueryClient();
    const year = new Date().getFullYear();

    const { data, isPending } = useQuery({
        queryKey: ['leaveBalances', year],
        queryFn: () => leaveApi.balances({ year })
    });

    const accrue = useMutation({
        mutationFn: () => leaveApi.accrue({ year }),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['leaveBalances'] });
            onError(null);
        },
        onError: error => onError(error.message)
    });

    return (
        <Card
            title={`Balances for ${year}`}
            action={canApprove && (
                <Button size="sm" variant="secondary" onClick={() => accrue.mutate()}
                    disabled={accrue.isPending}>
                    {accrue.isPending ? 'Crediting…' : 'Credit annual leave'}
                </Button>
            )}
        >
            <DataTable
                loading={isPending}
                rows={data}
                empty="No balances yet. Credit the year's leave to create them."
                columns={[
                    { key: 'employeeName', header: 'Employee' },
                    {
                        key: 'leaveTypeCode', header: 'Type', nowrap: true,
                        render: r => <span className="font-mono text-[0.8125rem]">{r.leaveTypeCode}</span>
                    },
                    { key: 'leaveTypeName', header: 'Name' },
                    { key: 'credited', header: 'Credited', align: 'right',
                      render: r => <span className="tabular-nums">{r.credited}</span> },
                    { key: 'used', header: 'Used', align: 'right',
                      render: r => <span className="tabular-nums">{r.used}</span> },
                    {
                        key: 'remaining', header: 'Remaining', align: 'right',
                        render: r => (
                            <span className={'tabular-nums font-medium ' + (r.remaining <= 0 ? 'text-ink-45' : 'text-peso')}>
                                {r.remaining}
                            </span>
                        )
                    }
                ]}
            />
        </Card>
    );
}

function FileLeaveButton({ onError }) {
    const queryClient = useQueryClient();
    const [open, setOpen] = useState(false);
    const [form, setForm] = useState({ leaveTypeId: '', startDate: '', endDate: '', reason: '' });

    const { data: types } = useQuery({ queryKey: ['leaveTypes'], queryFn: () => leaveApi.types() });

    const file = useMutation({
        mutationFn: () => leaveApi.file(form),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['leaveRequests'] });
            setOpen(false);
            setForm({ leaveTypeId: '', startDate: '', endDate: '', reason: '' });
            onError(null);
        },
        onError: error => onError(error.problem?.errors
            ? Object.values(error.problem.errors).flat().join(' ')
            : error.message)
    });

    if (!open) {
        return (
            <Button onClick={() => setOpen(true)}>
                <Plus size={15} />
                File leave
            </Button>
        );
    }

    const complete = form.leaveTypeId && form.startDate && form.endDate;

    return (
        <Card title="File leave" className="w-full">
            <div className="p-4 space-y-4">
                <div className="grid gap-4 sm:grid-cols-2">
                    <Field label="Leave type">
                        <select
                            value={form.leaveTypeId}
                            onChange={event => setForm({ ...form, leaveTypeId: event.target.value })}
                            className="w-full h-10 px-2.5 bg-white border border-line rounded-sm text-[0.9375rem]"
                        >
                            <option value="">Choose…</option>
                            {types?.map(t => (
                                <option key={t.id} value={t.id}>
                                    {t.code} — {t.name}{t.isPaid ? '' : ' (unpaid)'}
                                </option>
                            ))}
                        </select>
                    </Field>
                    <Field label="Reason">
                        <Input value={form.reason}
                            onChange={event => setForm({ ...form, reason: event.target.value })} />
                    </Field>
                    <Field label="First day">
                        <Input type="date" value={form.startDate}
                            onChange={event => setForm({
                                ...form,
                                startDate: event.target.value,
                                endDate: form.endDate || event.target.value
                            })} />
                    </Field>
                    <Field label="Last day">
                        <Input type="date" value={form.endDate}
                            onChange={event => setForm({ ...form, endDate: event.target.value })} />
                    </Field>
                </div>

                <div className="flex gap-2">
                    <Button onClick={() => file.mutate()} disabled={file.isPending || !complete}>
                        {file.isPending ? 'Filing…' : 'File request'}
                    </Button>
                    <Button variant="secondary" onClick={() => setOpen(false)}>Cancel</Button>
                </div>
            </div>
        </Card>
    );
}

function IconButton({ children, onClick, tone, label }) {
    const tones = {
        good: 'border-peso/30 text-peso hover:bg-peso-wash',
        bad: 'border-flag/30 text-flag hover:bg-flag-wash'
    };

    return (
        <button onClick={onClick} aria-label={label} title={label}
            className={`grid h-7 w-7 place-items-center rounded-sm border ${tones[tone]}`}>
            {children}
        </button>
    );
}
