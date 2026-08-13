import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CalendarPlus, Lock, Upload } from 'lucide-react';
import {
    STATUS_TONES, attendanceApi, monthRange, toApiTime, toInputTime
} from '../api/attendance';
import { employeesApi } from '../api/employees';
import { ROLES, useAuth } from '../auth/authContext';
import { Alert, Badge, Button, Card } from '../components/ui';
import DtrImportPanel from '../components/DtrImportPanel';

const MONTHS = [
    'January', 'February', 'March', 'April', 'May', 'June',
    'July', 'August', 'September', 'October', 'November', 'December'
];

export default function AttendancePage() {
    const queryClient = useQueryClient();
    const { hasRole, user } = useAuth();
    const canEdit = hasRole(ROLES.admin, ROLES.hr);

    const today = new Date();
    const [year, setYear] = useState(today.getFullYear());
    const [month, setMonth] = useState(today.getMonth() + 1);
    const [employeeId, setEmployeeId] = useState(user?.employeeId ?? '');
    const [error, setError] = useState(null);
    const [importing, setImporting] = useState(false);

    const range = monthRange(year, month);

    const { data: employees } = useQuery({
        queryKey: ['employees', 'picker'],
        queryFn: () => employeesApi.list({ pageSize: 200, sort: 'name' }),
        enabled: canEdit || hasRole(ROLES.payroll)
    });

    const { data: records, isPending } = useQuery({
        queryKey: ['attendance', employeeId, range.from, range.to],
        queryFn: () => attendanceApi.list({ employeeId, ...range }),
        enabled: Boolean(employeeId)
    });

    const generate = useMutation({
        mutationFn: () => attendanceApi.generate({ employeeId: employeeId || null, ...range }),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['attendance'] });
            setError(null);
        },
        onError: mutationError => setError(mutationError.message)
    });

    const totals = (records ?? []).reduce((sum, r) => ({
        regular: sum.regular + r.regularHours,
        overtime: sum.overtime + r.overtimeHoursApproved,
        night: sum.night + r.nightDifferentialHours,
        late: sum.late + r.lateMinutes,
        undertime: sum.undertime + r.undertimeMinutes,
        absent: sum.absent + (r.status === 'Absent' ? 1 : 0)
    }), { regular: 0, overtime: 0, night: 0, late: 0, undertime: 0, absent: 0 });

    return (
        <div className="space-y-4">
            <header className="flex flex-wrap items-center justify-between gap-3">
                <div>
                    <h1 className="text-xl font-semibold tracking-tight">Attendance</h1>
                    <p className="mt-0.5 text-[0.8125rem] text-ink-45">
                        Daily time records. Hours are recomputed from the punches on every save.
                    </p>
                </div>

                {canEdit && (
                    <div className="flex gap-2">
                        <Button variant="secondary" onClick={() => generate.mutate()}
                            disabled={generate.isPending}>
                            <CalendarPlus size={15} />
                            {generate.isPending ? 'Generating…' : 'Generate missing days'}
                        </Button>
                        <Button onClick={() => setImporting(true)}>
                            <Upload size={15} />
                            Import
                        </Button>
                    </div>
                )}
            </header>

            <div className="flex flex-wrap items-center gap-2">
                {(canEdit || hasRole(ROLES.payroll)) && (
                    <select
                        value={employeeId}
                        onChange={event => setEmployeeId(event.target.value)}
                        className="h-9 px-2.5 bg-white border border-line rounded-sm text-sm min-w-56"
                    >
                        <option value="">Choose an employee</option>
                        {employees?.items?.map(e => (
                            <option key={e.id} value={e.id}>{e.employeeNo} — {e.fullName}</option>
                        ))}
                    </select>
                )}

                <select value={month} onChange={event => setMonth(Number(event.target.value))}
                    className="h-9 px-2.5 bg-white border border-line rounded-sm text-sm">
                    {MONTHS.map((name, index) => (
                        <option key={name} value={index + 1}>{name}</option>
                    ))}
                </select>

                <select value={year} onChange={event => setYear(Number(event.target.value))}
                    className="h-9 px-2.5 bg-white border border-line rounded-sm text-sm tabular-nums">
                    {[year - 1, year, year + 1].map(value => (
                        <option key={value} value={value}>{value}</option>
                    ))}
                </select>
            </div>

            {importing && <DtrImportPanel onClose={() => setImporting(false)} />}

            {error && <Alert>{error}</Alert>}

            {!employeeId ? (
                <Card><p className="px-4 py-12 text-center text-sm text-ink-45">
                    Choose an employee to see their daily time record.
                </p></Card>
            ) : (
                <>
                    <div className="grid grid-cols-2 sm:grid-cols-6 gap-px bg-line border border-line rounded-sm overflow-hidden">
                        <Total label="Regular" value={`${totals.regular.toFixed(2)} h`} />
                        <Total label="Overtime" value={`${totals.overtime.toFixed(2)} h`} />
                        <Total label="Night diff." value={`${totals.night.toFixed(2)} h`} />
                        <Total label="Late" value={`${totals.late.toFixed(0)} min`} tone={totals.late > 0 ? 'bad' : null} />
                        <Total label="Undertime" value={`${totals.undertime.toFixed(0)} min`} tone={totals.undertime > 0 ? 'bad' : null} />
                        <Total label="Absent" value={`${totals.absent} d`} tone={totals.absent > 0 ? 'bad' : null} />
                    </div>

                    <Card>
                        {isPending ? (
                            <p className="px-4 py-12 text-center text-sm text-ink-45">Loading…</p>
                        ) : records?.length ? (
                            <DtrTable records={records} canEdit={canEdit} onError={setError} />
                        ) : (
                            <p className="px-4 py-12 text-center text-sm text-ink-45">
                                No records for this month. Use “Generate missing days” to create the sheet.
                            </p>
                        )}
                    </Card>
                </>
            )}
        </div>
    );
}

function Total({ label, value, tone }) {
    return (
        <div className="bg-card px-3 py-2.5">
            <p className="eyebrow">{label}</p>
            <p className={'mt-0.5 text-[0.9375rem] tabular-nums ' + (tone === 'bad' ? 'text-flag' : '')}>
                {value}
            </p>
        </div>
    );
}

function DtrTable({ records, canEdit, onError }) {
    return (
        <div className="overflow-x-auto">
            <table className="greenbar w-full text-sm border-collapse">
                <thead>
                    <tr className="border-b border-line text-ink-70">
                        <th className="px-3 py-2 text-left font-semibold whitespace-nowrap">Date</th>
                        <th className="px-3 py-2 text-left font-semibold">Status</th>
                        <th className="px-3 py-2 text-left font-semibold">In</th>
                        <th className="px-3 py-2 text-left font-semibold">Out</th>
                        <th className="px-3 py-2 text-right font-semibold">Regular</th>
                        <th className="px-3 py-2 text-right font-semibold">OT</th>
                        <th className="px-3 py-2 text-right font-semibold">ND</th>
                        <th className="px-3 py-2 text-right font-semibold">Late</th>
                        <th className="px-3 py-2 text-left font-semibold">Note</th>
                    </tr>
                </thead>
                <tbody>
                    {records.map(record => (
                        <DtrRow key={record.id} record={record} canEdit={canEdit} onError={onError} />
                    ))}
                </tbody>
            </table>
        </div>
    );
}

function DtrRow({ record, canEdit, onError }) {
    const queryClient = useQueryClient();
    const [timeIn, setTimeIn] = useState(toInputTime(record.timeIn));
    const [timeOut, setTimeOut] = useState(toInputTime(record.timeOut));

    const save = useMutation({
        mutationFn: () => attendanceApi.update(record.id, {
            timeIn: toApiTime(timeIn),
            timeOut: toApiTime(timeOut),
            breakOut: record.breakOut,
            breakIn: record.breakIn,
            status: timeIn && timeOut ? 'Present' : record.status,
            remarks: record.remarks
        }),
        onSuccess: () => queryClient.invalidateQueries({ queryKey: ['attendance'] }),
        onError: error => onError(error.message)
    });

    const editable = canEdit && !record.isLocked;
    const weekday = new Date(`${record.date}T00:00:00`)
        .toLocaleDateString('en-PH', { weekday: 'short' });

    return (
        <tr className="border-b border-line-soft last:border-0">
            <td className="px-3 py-1.5 whitespace-nowrap tabular-nums">
                {record.date}
                <span className="ml-1.5 text-[0.75rem] text-ink-45">{weekday}</span>
            </td>
            <td className="px-3 py-1.5 whitespace-nowrap">
                <span className="flex items-center gap-1.5">
                    <Badge tone={STATUS_TONES[record.status] ?? 'neutral'}>{record.status}</Badge>
                    {record.holidayName && (
                        <span className="text-[0.75rem] text-ink-45" title={record.holidayType}>
                            {record.holidayName}
                        </span>
                    )}
                    {record.isLocked && <Lock size={12} className="text-ink-45" aria-label="Locked" />}
                </span>
            </td>
            <td className="px-3 py-1.5">
                <TimeCell value={timeIn} onChange={setTimeIn} onCommit={save.mutate} editable={editable} />
            </td>
            <td className="px-3 py-1.5">
                <span className="flex items-center gap-1">
                    <TimeCell value={timeOut} onChange={setTimeOut} onCommit={save.mutate} editable={editable} />
                    {record.crossesMidnight && (
                        <span className="text-[0.6875rem] text-vault" title="Shift crosses midnight">+1</span>
                    )}
                </span>
            </td>
            <td className="px-3 py-1.5 text-right tabular-nums">{fmt(record.regularHours)}</td>
            <td className="px-3 py-1.5 text-right tabular-nums">
                {fmt(record.overtimeHoursApproved)}
                {record.overtimeHoursRendered > record.overtimeHoursApproved && (
                    <span className="ml-1 text-[0.6875rem] text-amber"
                        title={`${fmt(record.overtimeHoursRendered)} h rendered, awaiting approval`}>
                        ({fmt(record.overtimeHoursRendered)})
                    </span>
                )}
            </td>
            <td className="px-3 py-1.5 text-right tabular-nums">{fmt(record.nightDifferentialHours)}</td>
            <td className={'px-3 py-1.5 text-right tabular-nums ' + (record.lateMinutes > 0 ? 'text-flag' : '')}>
                {record.lateMinutes > 0 ? `${record.lateMinutes.toFixed(0)}m` : '—'}
            </td>
            <td className="px-3 py-1.5 text-[0.8125rem] text-ink-45">{record.remarks ?? ''}</td>
        </tr>
    );
}

function TimeCell({ value, onChange, onCommit, editable }) {
    if (!editable) {
        return <span className="tabular-nums text-ink-70">{value || '—'}</span>;
    }

    return (
        <input
            type="time"
            value={value}
            onChange={event => onChange(event.target.value)}
            onBlur={onCommit}
            className="h-7 w-24 px-1.5 bg-white border border-line rounded-sm text-[0.8125rem] tabular-nums"
        />
    );
}

const fmt = value => (value > 0 ? value.toFixed(2) : '—');
