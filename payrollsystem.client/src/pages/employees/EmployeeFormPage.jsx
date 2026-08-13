import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft } from 'lucide-react';
import {
    CIVIL_STATUSES, EMPLOYMENT_STATUSES, PAY_FREQUENCIES, PAY_TYPES, SEXES,
    employeesApi, humanize, orgApi
} from '../../api/employees';
import { Alert, Badge, Button, Card, Field, Input, Peso } from '../../components/ui';

const BLANK = {
    firstName: '', middleName: '', lastName: '', suffix: '',
    birthDate: '', sex: '', civilStatus: '',
    email: '', mobileNumber: '', addressLine: '', city: '', province: '', postalCode: '',
    hireDate: '', regularizationDate: '', employmentStatus: 'Probationary',
    departmentId: '', positionId: '', workScheduleId: '',
    payType: 'Monthly', payFrequency: 'SemiMonthly', baseRate: '',
    isMinimumWageEarner: false,
    isExemptFromSss: false, isExemptFromPhilHealth: false, isExemptFromPagIbig: false,
    tin: '', sssNumber: '', philHealthNumber: '', pagIbigNumber: '',
    bankName: '', bankAccountNumber: ''
};

/** Only the fields the form owns, with nulls flattened to the empty strings inputs need. */
function seed(employee) {
    return {
        ...BLANK,
        ...Object.fromEntries(
            Object.keys(BLANK).map(key => [key, employee[key] ?? BLANK[key]])
        )
    };
}

export default function EmployeeFormPage() {
    const { id } = useParams();
    const isNew = id === undefined;

    const { data: employee, isPending: loadingEmployee } = useQuery({
        queryKey: ['employee', id],
        queryFn: () => employeesApi.get(id),
        enabled: !isNew
    });

    const { data: departments } = useQuery({ queryKey: ['departments'], queryFn: () => orgApi.departments() });
    const { data: positions } = useQuery({ queryKey: ['positions'], queryFn: () => orgApi.positions() });
    const { data: schedules } = useQuery({ queryKey: ['workSchedules'], queryFn: () => orgApi.workSchedules() });

    if (!isNew && loadingEmployee) {
        return <p className="text-sm text-ink-45">Loading…</p>;
    }

    // Mounting the form only once the record has arrived lets it seed state from
    // props, rather than syncing an effect into state after the fact.
    return (
        <EmployeeForm
            key={id ?? 'new'}
            id={id}
            isNew={isNew}
            employee={employee}
            departments={departments}
            positions={positions}
            schedules={schedules}
        />
    );
}

function EmployeeForm({ id, isNew, employee, departments, positions, schedules }) {
    const navigate = useNavigate();
    const queryClient = useQueryClient();

    const [form, setForm] = useState(() => (employee ? seed(employee) : BLANK));
    const [fieldErrors, setFieldErrors] = useState({});
    const [formError, setFormError] = useState(null);

    const save = useMutation({
        mutationFn: payload => isNew
            ? employeesApi.create(payload)
            : employeesApi.update(id, payload),
        onSuccess: saved => {
            queryClient.invalidateQueries({ queryKey: ['employees'] });
            queryClient.invalidateQueries({ queryKey: ['employee', id] });
            navigate(`/employees/${saved.id}`);
        },
        onError: error => {
            // ValidationProblemDetails maps errors to field names; anything else is
            // a single message for the top of the form.
            const errors = error.problem?.errors;

            if (errors) {
                setFieldErrors(
                    Object.fromEntries(
                        Object.entries(errors).map(([field, messages]) => [field, messages.join(' ')])
                    )
                );
                setFormError('Some fields need attention.');
            } else {
                setFormError(error.message);
            }
        }
    });

    function set(field, value) {
        setForm(current => ({ ...current, [field]: value }));
        setFieldErrors(current => ({ ...current, [field]: undefined }));
    }

    function handleSubmit(event) {
        event.preventDefault();
        setFieldErrors({});
        setFormError(null);

        save.mutate({
            ...form,
            baseRate: Number(form.baseRate) || 0,
            // The API distinguishes "not provided" from "empty"; the form only has blanks.
            birthDate: form.birthDate || null,
            regularizationDate: form.regularizationDate || null,
            departmentId: form.departmentId || null,
            positionId: form.positionId || null,
            workScheduleId: form.workScheduleId || null,
            sex: form.sex || null,
            civilStatus: form.civilStatus || null
        });
    }

    const rateUnit = form.payType === 'Monthly' ? 'per month'
        : form.payType === 'Daily' ? 'per day' : 'per hour';

    return (
        <form onSubmit={handleSubmit} className="max-w-3xl space-y-4">
            <header className="flex items-center gap-3">
                <button
                    type="button"
                    onClick={() => navigate(-1)}
                    className="grid h-8 w-8 place-items-center rounded-sm border border-line bg-white hover:bg-paper"
                    aria-label="Go back"
                >
                    <ArrowLeft size={15} />
                </button>
                <div>
                    <h1 className="text-xl font-semibold tracking-tight">
                        {isNew ? 'Add employee' : employee?.fullName}
                    </h1>
                    {!isNew && (
                        <p className="mt-0.5 font-mono text-[0.8125rem] text-ink-45">
                            {employee?.employeeNo}
                        </p>
                    )}
                </div>
            </header>

            {formError && <Alert>{formError}</Alert>}

            <Card title="Personal">
                <div className="p-4 grid gap-4 sm:grid-cols-2">
                    <Field label="First name" error={fieldErrors.firstName}>
                        <Input value={form.firstName} onChange={e => set('firstName', e.target.value)}
                            invalid={Boolean(fieldErrors.firstName)} required />
                    </Field>
                    <Field label="Last name" error={fieldErrors.lastName}>
                        <Input value={form.lastName} onChange={e => set('lastName', e.target.value)}
                            invalid={Boolean(fieldErrors.lastName)} required />
                    </Field>
                    <Field label="Middle name" error={fieldErrors.middleName}>
                        <Input value={form.middleName} onChange={e => set('middleName', e.target.value)} />
                    </Field>
                    <Field label="Suffix" hint="Jr., III, and the like">
                        <Input value={form.suffix} onChange={e => set('suffix', e.target.value)} />
                    </Field>
                    <Field label="Birth date" error={fieldErrors.birthDate}>
                        <Input type="date" value={form.birthDate} onChange={e => set('birthDate', e.target.value)}
                            invalid={Boolean(fieldErrors.birthDate)} />
                    </Field>
                    <Field label="Sex">
                        <Picker value={form.sex} onChange={v => set('sex', v)} options={SEXES} blank="Not stated" />
                    </Field>
                    <Field label="Civil status">
                        <Picker value={form.civilStatus} onChange={v => set('civilStatus', v)}
                            options={CIVIL_STATUSES} blank="Not stated" />
                    </Field>
                    <Field label="Mobile number">
                        <Input value={form.mobileNumber} onChange={e => set('mobileNumber', e.target.value)} />
                    </Field>
                    <Field label="Email" error={fieldErrors.email}>
                        <Input type="email" value={form.email} onChange={e => set('email', e.target.value)}
                            invalid={Boolean(fieldErrors.email)} />
                    </Field>
                </div>
            </Card>

            <Card title="Employment">
                <div className="p-4 grid gap-4 sm:grid-cols-2">
                    <Field label="Hire date" error={fieldErrors.hireDate}>
                        <Input type="date" value={form.hireDate} onChange={e => set('hireDate', e.target.value)}
                            invalid={Boolean(fieldErrors.hireDate)} required />
                    </Field>
                    <Field label="Employment status">
                        <Picker value={form.employmentStatus} onChange={v => set('employmentStatus', v)}
                            options={EMPLOYMENT_STATUSES} />
                    </Field>
                    <Field label="Regularization date" error={fieldErrors.regularizationDate}
                        hint="Leave blank until regularized">
                        <Input type="date" value={form.regularizationDate}
                            onChange={e => set('regularizationDate', e.target.value)}
                            invalid={Boolean(fieldErrors.regularizationDate)} />
                    </Field>
                    <Field label="Department">
                        <Picker value={form.departmentId} onChange={v => set('departmentId', v)}
                            options={departments?.map(d => [d.id, d.name])} blank="Unassigned" />
                    </Field>
                    <Field label="Position">
                        <Picker value={form.positionId} onChange={v => set('positionId', v)}
                            options={positions?.map(p => [p.id, p.title])} blank="Unassigned" />
                    </Field>
                    <Field label="Work schedule">
                        <Picker value={form.workScheduleId} onChange={v => set('workScheduleId', v)}
                            options={schedules?.map(s => [s.id, s.name])} blank="Unassigned" />
                    </Field>
                </div>
            </Card>

            <Card title="Compensation">
                <div className="p-4 grid gap-4 sm:grid-cols-2">
                    <Field label="Pay type">
                        <Picker value={form.payType} onChange={v => set('payType', v)} options={PAY_TYPES} />
                    </Field>
                    <Field label="Pay frequency">
                        <Picker value={form.payFrequency} onChange={v => set('payFrequency', v)}
                            options={PAY_FREQUENCIES} render={humanize} />
                    </Field>
                    <Field label={`Base rate (${rateUnit})`} error={fieldErrors.baseRate}>
                        <Input type="number" step="0.01" min="0" value={form.baseRate}
                            onChange={e => set('baseRate', e.target.value)}
                            invalid={Boolean(fieldErrors.baseRate)} required />
                    </Field>
                    <div className="flex items-end pb-1">
                        <p className="text-sm text-ink-45">
                            {form.baseRate > 0 && <><Peso value={form.baseRate} /> {rateUnit}</>}
                        </p>
                    </div>
                </div>

                <div className="px-4 pb-4 space-y-2">
                    <Check checked={form.isMinimumWageEarner} onChange={v => set('isMinimumWageEarner', v)}
                        label="Minimum wage earner"
                        hint="Exempt from income tax on basic pay, holiday pay, overtime and night differential (RA 9504)." />
                </div>
            </Card>

            <Card title="Government identifiers">
                <div className="p-4 grid gap-4 sm:grid-cols-2">
                    <Field label="TIN" error={fieldErrors.tin} hint="9 digits, plus branch code">
                        <Input value={form.tin} onChange={e => set('tin', e.target.value)}
                            invalid={Boolean(fieldErrors.tin)} className="font-mono" />
                    </Field>
                    <Field label="SSS number" error={fieldErrors.sssNumber} hint="10 digits">
                        <Input value={form.sssNumber} onChange={e => set('sssNumber', e.target.value)}
                            invalid={Boolean(fieldErrors.sssNumber)} className="font-mono" />
                    </Field>
                    <Field label="PhilHealth number" error={fieldErrors.philHealthNumber} hint="12 digits">
                        <Input value={form.philHealthNumber} onChange={e => set('philHealthNumber', e.target.value)}
                            invalid={Boolean(fieldErrors.philHealthNumber)} className="font-mono" />
                    </Field>
                    <Field label="Pag-IBIG MID" error={fieldErrors.pagIbigNumber} hint="12 digits">
                        <Input value={form.pagIbigNumber} onChange={e => set('pagIbigNumber', e.target.value)}
                            invalid={Boolean(fieldErrors.pagIbigNumber)} className="font-mono" />
                    </Field>
                </div>

                <div className="px-4 pb-4 space-y-2 border-t border-line-soft pt-4">
                    <p className="eyebrow">Contribution exemptions</p>
                    <Check checked={form.isExemptFromSss} onChange={v => set('isExemptFromSss', v)} label="Exempt from SSS" />
                    <Check checked={form.isExemptFromPhilHealth} onChange={v => set('isExemptFromPhilHealth', v)} label="Exempt from PhilHealth" />
                    <Check checked={form.isExemptFromPagIbig} onChange={v => set('isExemptFromPagIbig', v)} label="Exempt from Pag-IBIG" />
                </div>
            </Card>

            <Card title="Payout">
                <div className="p-4 grid gap-4 sm:grid-cols-2">
                    <Field label="Bank">
                        <Input value={form.bankName} onChange={e => set('bankName', e.target.value)} />
                    </Field>
                    <Field label="Account number">
                        <Input value={form.bankAccountNumber} onChange={e => set('bankAccountNumber', e.target.value)}
                            className="font-mono" />
                    </Field>
                </div>
            </Card>

            <div className="flex items-center gap-2 pb-6">
                <Button type="submit" disabled={save.isPending}>
                    {save.isPending ? 'Saving…' : isNew ? 'Add employee' : 'Save changes'}
                </Button>
                <Button type="button" variant="secondary" onClick={() => navigate(-1)}>Cancel</Button>
                {!isNew && employee && !employee.isActive && (
                    <Badge tone="neutral" className="ml-2">Separated {employee.separationDate}</Badge>
                )}
            </div>
        </form>
    );
}

function Picker({ value, onChange, options, blank, render = humanize }) {
    const entries = (options ?? []).map(option =>
        Array.isArray(option) ? option : [option, render(option)]);

    return (
        <select
            value={value ?? ''}
            onChange={event => onChange(event.target.value)}
            className="w-full h-10 px-2.5 bg-white border border-line rounded-sm text-[0.9375rem]"
        >
            {blank && <option value="">{blank}</option>}
            {entries.map(([optionValue, optionLabel]) => (
                <option key={optionValue} value={optionValue}>{optionLabel}</option>
            ))}
        </select>
    );
}

function Check({ checked, onChange, label, hint }) {
    return (
        <label className="flex gap-2.5 cursor-pointer">
            <input
                type="checkbox"
                checked={checked}
                onChange={event => onChange(event.target.checked)}
                className="mt-0.5 accent-vault"
            />
            <span>
                <span className="block text-sm">{label}</span>
                {hint && <span className="block text-[0.8125rem] text-ink-45">{hint}</span>}
            </span>
        </label>
    );
}
