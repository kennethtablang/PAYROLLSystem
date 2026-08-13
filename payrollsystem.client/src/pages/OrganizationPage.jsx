import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus } from 'lucide-react';
import { orgApi } from '../api/employees';
import { ROLES, useAuth } from '../auth/authContext';
import DataTable from '../components/DataTable';
import { Alert, Badge, Button, Card, Field, Input, Peso } from '../components/ui';

const TABS = [
    { key: 'departments', label: 'Departments' },
    { key: 'positions', label: 'Positions' },
    { key: 'schedules', label: 'Work schedules' }
];

export default function OrganizationPage() {
    const [tab, setTab] = useState('departments');

    return (
        <div className="space-y-4">
            <header>
                <h1 className="text-xl font-semibold tracking-tight">Organization</h1>
                <p className="mt-0.5 text-[0.8125rem] text-ink-45">
                    Departments, positions and shift patterns used across the employee masterfile.
                </p>
            </header>

            <div className="flex gap-1 border-b border-line">
                {TABS.map(({ key, label }) => (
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

            {tab === 'departments' && <Departments />}
            {tab === 'positions' && <Positions />}
            {tab === 'schedules' && <Schedules />}
        </div>
    );
}

function Departments() {
    const queryClient = useQueryClient();
    const { hasRole } = useAuth();
    const canEdit = hasRole(ROLES.admin, ROLES.hr);

    const [editing, setEditing] = useState(null);
    const [error, setError] = useState(null);

    const { data, isPending } = useQuery({
        queryKey: ['departments', 'all'],
        queryFn: () => orgApi.departments(true)
    });

    const save = useMutation({
        mutationFn: body => body.id
            ? orgApi.updateDepartment(body.id, body)
            : orgApi.createDepartment(body),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['departments'] });
            setEditing(null);
            setError(null);
        },
        onError: mutationError => setError(describe(mutationError))
    });

    const deactivate = useMutation({
        mutationFn: id => orgApi.deactivateDepartment(id),
        onSuccess: () => queryClient.invalidateQueries({ queryKey: ['departments'] }),
        onError: mutationError => setError(mutationError.message)
    });

    return (
        <Section
            title="Departments"
            canEdit={canEdit}
            onAdd={() => setEditing({ code: '', name: '', description: '', costCenter: '', isActive: true })}
            error={error}
        >
            {editing && (
                <EditRow onCancel={() => { setEditing(null); setError(null); }}
                    onSave={() => save.mutate(editing)} saving={save.isPending}>
                    <Field label="Code">
                        <Input value={editing.code} onChange={e => setEditing({ ...editing, code: e.target.value })}
                            className="font-mono uppercase" placeholder="FIN" />
                    </Field>
                    <Field label="Name">
                        <Input value={editing.name} onChange={e => setEditing({ ...editing, name: e.target.value })}
                            placeholder="Finance and Accounting" />
                    </Field>
                    <Field label="Cost center">
                        <Input value={editing.costCenter ?? ''}
                            onChange={e => setEditing({ ...editing, costCenter: e.target.value })} />
                    </Field>
                </EditRow>
            )}

            <DataTable
                loading={isPending}
                rows={data}
                empty="No departments yet."
                columns={[
                    { key: 'code', header: 'Code', nowrap: true,
                      render: r => <span className="font-mono text-[0.8125rem]">{r.code}</span> },
                    { key: 'name', header: 'Name',
                      render: r => (
                          <span className="flex items-center gap-2">
                              {r.name}
                              {!r.isActive && <Badge>Inactive</Badge>}
                          </span>
                      ) },
                    { key: 'costCenter', header: 'Cost center', render: r => r.costCenter ?? '—' },
                    { key: 'employeeCount', header: 'Headcount', align: 'right',
                      render: r => <span className="tabular-nums">{r.employeeCount}</span> },
                    ...(canEdit ? [{
                        key: 'actions', header: '', align: 'right', nowrap: true,
                        render: r => (
                            <span className="flex justify-end gap-1">
                                <RowButton onClick={() => setEditing({ ...r })}>Edit</RowButton>
                                {r.isActive && (
                                    <RowButton danger onClick={() => deactivate.mutate(r.id)}>
                                        Deactivate
                                    </RowButton>
                                )}
                            </span>
                        )
                    }] : [])
                ]}
            />
        </Section>
    );
}

function Positions() {
    const queryClient = useQueryClient();
    const { hasRole } = useAuth();
    const canEdit = hasRole(ROLES.admin, ROLES.hr);

    const [editing, setEditing] = useState(null);
    const [error, setError] = useState(null);

    const { data, isPending } = useQuery({
        queryKey: ['positions', 'all'],
        queryFn: () => orgApi.positions(true)
    });

    const save = useMutation({
        mutationFn: body => body.id ? orgApi.updatePosition(body.id, body) : orgApi.createPosition(body),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['positions'] });
            setEditing(null);
            setError(null);
        },
        onError: mutationError => setError(describe(mutationError))
    });

    const deactivate = useMutation({
        mutationFn: id => orgApi.deactivatePosition(id),
        onSuccess: () => queryClient.invalidateQueries({ queryKey: ['positions'] }),
        onError: mutationError => setError(mutationError.message)
    });

    return (
        <Section
            title="Positions"
            canEdit={canEdit}
            onAdd={() => setEditing({ code: '', title: '', isManagerial: false, isActive: true })}
            error={error}
        >
            {editing && (
                <EditRow onCancel={() => { setEditing(null); setError(null); }}
                    onSave={() => save.mutate({
                        ...editing,
                        minimumRate: editing.minimumRate ? Number(editing.minimumRate) : null,
                        maximumRate: editing.maximumRate ? Number(editing.maximumRate) : null
                    })}
                    saving={save.isPending}>
                    <Field label="Code">
                        <Input value={editing.code} onChange={e => setEditing({ ...editing, code: e.target.value })}
                            className="font-mono uppercase" placeholder="ACCT" />
                    </Field>
                    <Field label="Title">
                        <Input value={editing.title} onChange={e => setEditing({ ...editing, title: e.target.value })}
                            placeholder="Accountant" />
                    </Field>
                    <Field label="Minimum rate">
                        <Input type="number" value={editing.minimumRate ?? ''}
                            onChange={e => setEditing({ ...editing, minimumRate: e.target.value })} />
                    </Field>
                    <Field label="Maximum rate">
                        <Input type="number" value={editing.maximumRate ?? ''}
                            onChange={e => setEditing({ ...editing, maximumRate: e.target.value })} />
                    </Field>
                    <label className="flex items-center gap-2 text-sm sm:col-span-2">
                        <input type="checkbox" checked={editing.isManagerial}
                            onChange={e => setEditing({ ...editing, isManagerial: e.target.checked })}
                            className="accent-vault" />
                        Managerial or supervisory — not entitled to overtime or premium pay
                    </label>
                </EditRow>
            )}

            <DataTable
                loading={isPending}
                rows={data}
                empty="No positions yet."
                columns={[
                    { key: 'code', header: 'Code', nowrap: true,
                      render: r => <span className="font-mono text-[0.8125rem]">{r.code}</span> },
                    { key: 'title', header: 'Title',
                      render: r => (
                          <span className="flex items-center gap-2">
                              {r.title}
                              {r.isManagerial && <Badge tone="info">Managerial</Badge>}
                              {!r.isActive && <Badge>Inactive</Badge>}
                          </span>
                      ) },
                    { key: 'range', header: 'Salary band', align: 'right', nowrap: true,
                      render: r => r.minimumRate || r.maximumRate
                          ? <span><Peso value={r.minimumRate ?? 0} />–<Peso value={r.maximumRate ?? 0} /></span>
                          : '—' },
                    { key: 'employeeCount', header: 'Headcount', align: 'right',
                      render: r => <span className="tabular-nums">{r.employeeCount}</span> },
                    ...(canEdit ? [{
                        key: 'actions', header: '', align: 'right', nowrap: true,
                        render: r => (
                            <span className="flex justify-end gap-1">
                                <RowButton onClick={() => setEditing({ ...r })}>Edit</RowButton>
                                {r.isActive && (
                                    <RowButton danger onClick={() => deactivate.mutate(r.id)}>
                                        Deactivate
                                    </RowButton>
                                )}
                            </span>
                        )
                    }] : [])
                ]}
            />
        </Section>
    );
}

// Enums cross the wire as names, so DayOfWeek arrives as "Monday", not 1.
const DAY_ABBREVIATIONS = {
    Sunday: 'Sun', Monday: 'Mon', Tuesday: 'Tue', Wednesday: 'Wed',
    Thursday: 'Thu', Friday: 'Fri', Saturday: 'Sat'
};

function Schedules() {
    const { data, isPending } = useQuery({
        queryKey: ['workSchedules'],
        queryFn: () => orgApi.workSchedules()
    });

    if (isPending) return <p className="text-sm text-ink-45">Loading…</p>;

    return (
        <div className="grid gap-4 sm:grid-cols-2">
            {data?.map(schedule => (
                <Card key={schedule.id} title={schedule.name}>
                    <div className="p-4 space-y-3">
                        {schedule.description && (
                            <p className="text-[0.8125rem] text-ink-45">{schedule.description}</p>
                        )}

                        <div className="flex gap-1">
                            {schedule.days.map(day => (
                                <div
                                    key={day.dayOfWeek}
                                    title={day.isRestDay
                                        ? 'Rest day'
                                        : `${day.startTime}–${day.endTime}, ${day.breakMinutes} min break`}
                                    className={
                                        'flex-1 rounded-sm px-1 py-1.5 text-center text-[0.6875rem] font-medium ' +
                                        (day.isRestDay
                                            ? 'bg-line-soft text-ink-45'
                                            : 'bg-vault-wash text-vault')
                                    }
                                >
                                    {DAY_ABBREVIATIONS[day.dayOfWeek] ?? day.dayOfWeek}
                                </div>
                            ))}
                        </div>

                        <dl className="grid grid-cols-3 gap-3 pt-1 text-[0.8125rem]">
                            <div>
                                <dt className="text-ink-45">Hours/day</dt>
                                <dd className="tabular-nums">{schedule.standardHoursPerDay}</dd>
                            </div>
                            <div>
                                <dt className="text-ink-45">Grace</dt>
                                <dd className="tabular-nums">{schedule.gracePeriodMinutes} min</dd>
                            </div>
                            <div>
                                <dt className="text-ink-45">Assigned</dt>
                                <dd className="tabular-nums">{schedule.employeeCount}</dd>
                            </div>
                        </dl>
                    </div>
                </Card>
            ))}
        </div>
    );
}

// ---- small shared pieces -------------------------------------------------

function Section({ title, canEdit, onAdd, error, children }) {
    return (
        <div className="space-y-3">
            {error && <Alert>{error}</Alert>}

            <div className="bg-card border border-line rounded-sm">
                <header className="flex items-center justify-between px-4 h-12 border-b border-line-soft">
                    <h2 className="text-[0.9375rem] font-semibold">{title}</h2>
                    {canEdit && (
                        <Button size="sm" variant="secondary" onClick={onAdd}>
                            <Plus size={14} />
                            Add
                        </Button>
                    )}
                </header>
                {children}
            </div>
        </div>
    );
}

function EditRow({ children, onSave, onCancel, saving }) {
    return (
        <div className="border-b border-line bg-vault-wash/40 p-4">
            <div className="grid gap-4 sm:grid-cols-2">{children}</div>
            <div className="mt-4 flex gap-2">
                <Button size="sm" onClick={onSave} disabled={saving}>
                    {saving ? 'Saving…' : 'Save'}
                </Button>
                <Button size="sm" variant="secondary" onClick={onCancel}>Cancel</Button>
            </div>
        </div>
    );
}

function RowButton({ children, onClick, danger = false }) {
    return (
        <button
            onClick={event => { event.stopPropagation(); onClick(); }}
            className={
                'h-7 px-2 rounded-sm text-[0.8125rem] border transition-colors ' +
                (danger
                    ? 'border-flag/30 text-flag hover:bg-flag-wash'
                    : 'border-line text-ink-70 hover:bg-paper hover:text-ink')
            }
        >
            {children}
        </button>
    );
}

function describe(error) {
    const errors = error.problem?.errors;
    return errors ? Object.values(errors).flat().join(' ') : error.message;
}
