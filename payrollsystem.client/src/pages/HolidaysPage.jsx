import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Trash2 } from 'lucide-react';
import { holidaysApi } from '../api/attendance';
import { ROLES, useAuth } from '../auth/authContext';
import { Alert, Badge, Button, Card, Field, Input } from '../components/ui';

const TYPES = [
    ['RegularHoliday', 'Regular holiday', '200% when worked, 100% when not'],
    ['SpecialNonWorkingDay', 'Special non-working', '130% when worked, unpaid when not'],
    ['SpecialWorkingDay', 'Special working', 'Paid as an ordinary day']
];

const TYPE_TONES = {
    RegularHoliday: 'bad',
    SpecialNonWorkingDay: 'warn',
    SpecialWorkingDay: 'neutral'
};

export default function HolidaysPage() {
    const queryClient = useQueryClient();
    const { hasRole } = useAuth();
    const canEdit = hasRole(ROLES.admin, ROLES.hr);

    const [year, setYear] = useState(new Date().getFullYear());
    const [adding, setAdding] = useState(null);
    const [error, setError] = useState(null);

    const { data, isPending } = useQuery({
        queryKey: ['holidays', year],
        queryFn: () => holidaysApi.list(year)
    });

    const create = useMutation({
        mutationFn: body => holidaysApi.create(body),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['holidays'] });
            setAdding(null);
            setError(null);
        },
        onError: mutationError => setError(describe(mutationError))
    });

    const remove = useMutation({
        mutationFn: id => holidaysApi.remove(id),
        onSuccess: () => queryClient.invalidateQueries({ queryKey: ['holidays'] }),
        onError: mutationError => setError(mutationError.message)
    });

    const movableCount = (data ?? []).filter(h => h.isMovable).length;

    return (
        <div className="max-w-3xl space-y-4">
            <header className="flex flex-wrap items-center justify-between gap-3">
                <div>
                    <h1 className="text-xl font-semibold tracking-tight">Holiday calendar</h1>
                    <p className="mt-0.5 text-[0.8125rem] text-ink-45">
                        Drives premium pay and keeps holidays out of leave-day counts.
                    </p>
                </div>

                <div className="flex items-center gap-2">
                    <select value={year} onChange={event => setYear(Number(event.target.value))}
                        className="h-9 px-2.5 bg-white border border-line rounded-sm text-sm tabular-nums">
                        {[year - 1, year, year + 1].map(value => (
                            <option key={value} value={value}>{value}</option>
                        ))}
                    </select>

                    {canEdit && (
                        <Button onClick={() => setAdding({
                            date: `${year}-01-01`,
                            name: '',
                            type: 'RegularHoliday',
                            isNationwide: true,
                            location: '',
                            isMovable: false
                        })}>
                            <Plus size={15} />
                            Add holiday
                        </Button>
                    )}
                </div>
            </header>

            {error && <Alert>{error}</Alert>}

            {movableCount > 0 && (
                <Alert tone="warn" title={`${movableCount} movable date${movableCount === 1 ? '' : 's'} in ${year}`}>
                    Holy Week, Eid and any dates moved by proclamation are fixed each year by
                    the President. Confirm these against the proclamation for {year} before
                    running payroll over them.
                </Alert>
            )}

            {adding && (
                <Card title="Add holiday">
                    <div className="p-4 space-y-4">
                        <div className="grid gap-4 sm:grid-cols-2">
                            <Field label="Date">
                                <Input type="date" value={adding.date}
                                    onChange={event => setAdding({ ...adding, date: event.target.value })} />
                            </Field>
                            <Field label="Name">
                                <Input value={adding.name} placeholder="Independence Day"
                                    onChange={event => setAdding({ ...adding, name: event.target.value })} />
                            </Field>
                        </div>

                        <fieldset>
                            <legend className="eyebrow mb-1.5">Type</legend>
                            <div className="space-y-1.5">
                                {TYPES.map(([value, label, effect]) => (
                                    <label key={value} className="flex gap-2.5 cursor-pointer">
                                        <input type="radio" name="holidayType" value={value}
                                            checked={adding.type === value}
                                            onChange={() => setAdding({ ...adding, type: value })}
                                            className="mt-1 accent-vault" />
                                        <span>
                                            <span className="block text-sm">{label}</span>
                                            <span className="block text-[0.8125rem] text-ink-45">{effect}</span>
                                        </span>
                                    </label>
                                ))}
                            </div>
                        </fieldset>

                        <label className="flex items-center gap-2 text-sm cursor-pointer">
                            <input type="checkbox" checked={adding.isMovable}
                                onChange={event => setAdding({ ...adding, isMovable: event.target.checked })}
                                className="accent-vault" />
                            Movable — set annually by proclamation
                        </label>

                        <label className="flex items-center gap-2 text-sm cursor-pointer">
                            <input type="checkbox" checked={!adding.isNationwide}
                                onChange={event => setAdding({ ...adding, isNationwide: !event.target.checked })}
                                className="accent-vault" />
                            Local holiday only
                        </label>

                        {!adding.isNationwide && (
                            <Field label="City or province">
                                <Input value={adding.location}
                                    onChange={event => setAdding({ ...adding, location: event.target.value })} />
                            </Field>
                        )}

                        <div className="flex gap-2">
                            <Button onClick={() => create.mutate(adding)}
                                disabled={create.isPending || !adding.name || !adding.date}>
                                {create.isPending ? 'Adding…' : 'Add holiday'}
                            </Button>
                            <Button variant="secondary" onClick={() => { setAdding(null); setError(null); }}>
                                Cancel
                            </Button>
                        </div>
                    </div>
                </Card>
            )}

            <Card>
                {isPending ? (
                    <p className="px-4 py-12 text-center text-sm text-ink-45">Loading…</p>
                ) : data?.length ? (
                    <ul className="divide-y divide-line-soft">
                        {data.map(holiday => (
                            <li key={holiday.id} className="flex items-center gap-3 px-4 py-2.5">
                                <div className="w-24 shrink-0">
                                    <p className="font-mono text-[0.8125rem] tabular-nums">{holiday.date}</p>
                                    <p className="text-[0.75rem] text-ink-45">
                                        {new Date(`${holiday.date}T00:00:00`)
                                            .toLocaleDateString('en-PH', { weekday: 'long' })}
                                    </p>
                                </div>

                                <div className="flex-1 min-w-0">
                                    <p className="text-sm">{holiday.name}</p>
                                    <p className="text-[0.75rem] text-ink-45">
                                        {holiday.isNationwide ? 'Nationwide' : holiday.location}
                                        {holiday.isMovable && ' · movable'}
                                    </p>
                                </div>

                                <Badge tone={TYPE_TONES[holiday.type]}>
                                    {holiday.type === 'RegularHoliday' ? 'Regular'
                                        : holiday.type === 'SpecialNonWorkingDay' ? 'Special non-working'
                                            : 'Special working'}
                                </Badge>

                                {canEdit && (
                                    <button
                                        onClick={() => remove.mutate(holiday.id)}
                                        aria-label={`Remove ${holiday.name}`}
                                        title="Remove"
                                        className="grid h-7 w-7 place-items-center rounded-sm border border-line text-ink-45 hover:border-flag/30 hover:text-flag hover:bg-flag-wash"
                                    >
                                        <Trash2 size={13} />
                                    </button>
                                )}
                            </li>
                        ))}
                    </ul>
                ) : (
                    <p className="px-4 py-12 text-center text-sm text-ink-45">
                        No holidays recorded for {year}. Add them before generating attendance.
                    </p>
                )}
            </Card>
        </div>
    );
}

function describe(error) {
    const errors = error.problem?.errors;
    return errors ? Object.values(errors).flat().join(' ') : error.message;
}
