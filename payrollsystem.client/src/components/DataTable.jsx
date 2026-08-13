import { ChevronDown, ChevronUp } from 'lucide-react';

/**
 * The greenbar table. Alternating pale bands come from continuous-form accounting
 * paper, and they earn their place here for the same reason they did there: they
 * keep your eye on one row across a wide set of columns.
 */
export default function DataTable({
    columns,
    rows,
    keyField = 'id',
    sort,
    onSortChange,
    onRowClick,
    empty,
    loading
}) {
    if (loading) {
        return <TableSkeleton columns={columns.length} />;
    }

    if (!rows?.length) {
        return <div className="px-4 py-12 text-center text-sm text-ink-45">{empty}</div>;
    }

    function toggleSort(field) {
        if (!onSortChange) return;
        onSortChange(sort === field ? `-${field}` : field);
    }

    return (
        <div className="overflow-x-auto">
            <table className="greenbar w-full text-sm border-collapse">
                <thead>
                    <tr className="border-b border-line">
                        {columns.map(column => {
                            const sortable = Boolean(column.sortField && onSortChange);
                            const active = sort?.replace('-', '') === column.sortField;
                            const descending = active && sort.startsWith('-');

                            return (
                                <th
                                    key={column.key}
                                    scope="col"
                                    className={
                                        'px-3 py-2 font-semibold text-ink-70 whitespace-nowrap ' +
                                        (column.align === 'right' ? 'text-right ' : 'text-left ')
                                    }
                                    aria-sort={active ? (descending ? 'descending' : 'ascending') : undefined}
                                >
                                    {sortable ? (
                                        <button
                                            onClick={() => toggleSort(column.sortField)}
                                            className={
                                                'inline-flex items-center gap-1 hover:text-ink ' +
                                                (column.align === 'right' ? 'flex-row-reverse' : '')
                                            }
                                        >
                                            {column.header}
                                            {active && (descending
                                                ? <ChevronDown size={13} />
                                                : <ChevronUp size={13} />)}
                                        </button>
                                    ) : column.header}
                                </th>
                            );
                        })}
                    </tr>
                </thead>
                <tbody>
                    {rows.map(row => (
                        <tr
                            key={row[keyField]}
                            onClick={onRowClick ? () => onRowClick(row) : undefined}
                            className={
                                'border-b border-line-soft last:border-0 ' +
                                (onRowClick ? 'cursor-pointer hover:bg-vault-wash' : '')
                            }
                        >
                            {columns.map(column => (
                                <td
                                    key={column.key}
                                    className={
                                        'px-3 py-2 ' +
                                        (column.align === 'right' ? 'text-right ' : '') +
                                        (column.nowrap ? 'whitespace-nowrap ' : '')
                                    }
                                >
                                    {column.render ? column.render(row) : row[column.key]}
                                </td>
                            ))}
                        </tr>
                    ))}
                </tbody>
            </table>
        </div>
    );
}

function TableSkeleton({ columns }) {
    return (
        <div className="p-3 space-y-2" aria-busy="true" aria-label="Loading">
            {Array.from({ length: 8 }, (_, row) => (
                <div key={row} className="flex gap-3">
                    {Array.from({ length: columns }, (_, cell) => (
                        <div key={cell} className="h-4 flex-1 rounded-sm bg-line-soft animate-pulse" />
                    ))}
                </div>
            ))}
        </div>
    );
}

export function Pagination({ page, pageSize, totalCount, totalPages, onPageChange }) {
    if (totalCount === 0) return null;

    const first = (page - 1) * pageSize + 1;
    const last = Math.min(page * pageSize, totalCount);

    return (
        <div className="flex items-center justify-between gap-4 px-3 h-12 border-t border-line-soft">
            <p className="text-[0.8125rem] text-ink-45 tabular-nums">
                {first}–{last} of {totalCount.toLocaleString('en-PH')}
            </p>

            <div className="flex items-center gap-1">
                <button
                    onClick={() => onPageChange(page - 1)}
                    disabled={page <= 1}
                    className="h-8 px-3 text-sm rounded-sm border border-line bg-white disabled:opacity-40 hover:bg-paper"
                >
                    Previous
                </button>
                <span className="px-2 text-[0.8125rem] text-ink-45 tabular-nums">
                    {page} / {totalPages || 1}
                </span>
                <button
                    onClick={() => onPageChange(page + 1)}
                    disabled={page >= totalPages}
                    className="h-8 px-3 text-sm rounded-sm border border-line bg-white disabled:opacity-40 hover:bg-paper"
                >
                    Next
                </button>
            </div>
        </div>
    );
}
