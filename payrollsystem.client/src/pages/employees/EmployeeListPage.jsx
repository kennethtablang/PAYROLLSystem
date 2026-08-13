import { useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Plus, Search } from 'lucide-react';
import { EMPLOYMENT_STATUSES, employeesApi, humanize, orgApi } from '../../api/employees';
import { useAuth } from '../../auth/authContext';
import { ROLES } from '../../auth/authContext';
import DataTable, { Pagination } from '../../components/DataTable';
import { Alert, Badge, Button, Peso } from '../../components/ui';

const PAGE_SIZE = 25;

export default function EmployeeListPage() {
    const navigate = useNavigate();
    const { hasRole } = useAuth();
    const canEdit = hasRole(ROLES.admin, ROLES.hr);

    const [search, setSearch] = useState('');
    const [debounced, setDebounced] = useState('');
    const [departmentId, setDepartmentId] = useState('');
    const [status, setStatus] = useState('');
    const [includeSeparated, setIncludeSeparated] = useState(false);
    const [sort, setSort] = useState('employeeNo');
    const [page, setPage] = useState(1);

    const debounceTimer = useRef(null);
    useEffect(() => () => clearTimeout(debounceTimer.current), []);

    // Typing shouldn't fire a request per keystroke. Debouncing happens in the
    // handler rather than an effect, so the page reset lands in the same update
    // as the new search term instead of a second render with a stale page.
    function handleSearchChange(value) {
        setSearch(value);
        clearTimeout(debounceTimer.current);

        debounceTimer.current = setTimeout(() => {
            setDebounced(value);
            setPage(1);
        }, 300);
    }

    /** Any filter change invalidates the page number, so they move together. */
    function applyFilter(setter) {
        return value => {
            setter(value);
            setPage(1);
        };
    }

    const { data: departments } = useQuery({
        queryKey: ['departments'],
        queryFn: () => orgApi.departments()
    });

    const params = useMemo(() => ({
        search: debounced,
        departmentId,
        employmentStatus: status,
        includeSeparated,
        sort,
        page,
        pageSize: PAGE_SIZE
    }), [debounced, departmentId, status, includeSeparated, sort, page]);

    const { data, isPending, error } = useQuery({
        queryKey: ['employees', params],
        queryFn: () => employeesApi.list(params),
        placeholderData: previous => previous
    });

    const columns = [
        {
            key: 'employeeNo',
            header: 'No.',
            sortField: 'employeeNo',
            nowrap: true,
            render: row => <span className="font-mono text-[0.8125rem]">{row.employeeNo}</span>
        },
        {
            key: 'fullName',
            header: 'Name',
            sortField: 'name',
            render: row => (
                <span className="flex items-center gap-2">
                    <span className="font-medium">{row.fullName}</span>
                    {!row.isActive && <Badge tone="neutral">Separated</Badge>}
                </span>
            )
        },
        { key: 'departmentName', header: 'Department', render: row => row.departmentName ?? '—' },
        { key: 'positionTitle', header: 'Position', render: row => row.positionTitle ?? '—' },
        {
            key: 'employmentStatus',
            header: 'Status',
            nowrap: true,
            render: row => (
                <Badge tone={row.employmentStatus === 'Regular' ? 'good' : 'neutral'}>
                    {humanize(row.employmentStatus)}
                </Badge>
            )
        },
        {
            key: 'baseRate',
            header: 'Base rate',
            align: 'right',
            sortField: 'baseRate',
            nowrap: true,
            render: row => (
                <span>
                    <Peso value={row.baseRate} />
                    <span className="ml-1 text-[0.75rem] text-ink-45">
                        /{row.payType === 'Monthly' ? 'mo' : row.payType === 'Daily' ? 'day' : 'hr'}
                    </span>
                </span>
            )
        },
        {
            key: 'hireDate',
            header: 'Hired',
            align: 'right',
            sortField: 'hireDate',
            nowrap: true,
            render: row => <span className="tabular-nums text-ink-70">{row.hireDate}</span>
        }
    ];

    return (
        <div className="space-y-4">
            <header className="flex flex-wrap items-center justify-between gap-3">
                <div>
                    <h1 className="text-xl font-semibold tracking-tight">Employees</h1>
                    <p className="mt-0.5 text-[0.8125rem] text-ink-45">
                        {data ? `${data.totalCount} on file` : 'Loading…'}
                    </p>
                </div>

                {canEdit && (
                    <Button onClick={() => navigate('/employees/new')}>
                        <Plus size={15} />
                        Add employee
                    </Button>
                )}
            </header>

            <div className="flex flex-wrap items-center gap-2">
                <div className="relative flex-1 min-w-56">
                    <Search size={15} className="absolute left-3 top-1/2 -translate-y-1/2 text-ink-45" />
                    <input
                        value={search}
                        onChange={event => handleSearchChange(event.target.value)}
                        placeholder="Search by name or employee number"
                        className="w-full h-9 pl-9 pr-3 bg-white border border-line rounded-sm text-sm placeholder:text-ink-25"
                    />
                </div>

                <Select value={departmentId} onChange={applyFilter(setDepartmentId)} label="All departments">
                    {departments?.map(d => (
                        <option key={d.id} value={d.id}>{d.name}</option>
                    ))}
                </Select>

                <Select value={status} onChange={applyFilter(setStatus)} label="All statuses">
                    {EMPLOYMENT_STATUSES.map(value => (
                        <option key={value} value={value}>{humanize(value)}</option>
                    ))}
                </Select>

                <label className="flex items-center gap-2 h-9 px-3 bg-white border border-line rounded-sm text-sm cursor-pointer">
                    <input
                        type="checkbox"
                        checked={includeSeparated}
                        onChange={event => applyFilter(setIncludeSeparated)(event.target.checked)}
                        className="accent-vault"
                    />
                    Include separated
                </label>
            </div>

            {error && <Alert>{error.message}</Alert>}

            <div className="bg-card border border-line rounded-sm">
                <DataTable
                    columns={columns}
                    rows={data?.items}
                    loading={isPending}
                    sort={sort}
                    onSortChange={applyFilter(setSort)}
                    onRowClick={row => navigate(`/employees/${row.id}`)}
                    empty={
                        debounced || departmentId || status
                            ? 'No employees match these filters.'
                            : 'No employees yet. Add the first one to get started.'
                    }
                />
                {data && (
                    <Pagination
                        page={data.page}
                        pageSize={data.pageSize}
                        totalCount={data.totalCount}
                        totalPages={data.totalPages}
                        onPageChange={setPage}
                    />
                )}
            </div>
        </div>
    );
}

function Select({ value, onChange, label, children }) {
    return (
        <select
            value={value}
            onChange={event => onChange(event.target.value)}
            className="h-9 px-2.5 bg-white border border-line rounded-sm text-sm"
        >
            <option value="">{label}</option>
            {children}
        </select>
    );
}
