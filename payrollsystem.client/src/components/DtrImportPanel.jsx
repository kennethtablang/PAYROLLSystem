import { useRef, useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { Upload } from 'lucide-react';
import { getAccessToken } from '../api/client';
import { Alert, Badge, Button, Card } from '../components/ui';

/**
 * Two-step import: the file is always previewed first, and nothing is written until
 * the result on screen has been accepted. A mis-mapped column would otherwise
 * overwrite a month of punches with no way back.
 */
export default function DtrImportPanel({ onClose }) {
    const queryClient = useQueryClient();
    const fileInput = useRef(null);

    const [file, setFile] = useState(null);
    const [preview, setPreview] = useState(null);
    const [committed, setCommitted] = useState(null);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState(null);

    async function send(dryRun) {
        setBusy(true);
        setError(null);

        try {
            const body = new FormData();
            body.append('file', file);

            const response = await fetch(`/api/v1/attendance/import?dryRun=${dryRun}`, {
                method: 'POST',
                headers: { Authorization: `Bearer ${getAccessToken()}` },
                body
            });

            const data = await response.json();

            if (!response.ok) {
                setError(data.detail ?? 'The import failed.');
                return;
            }

            if (dryRun) {
                setPreview(data);
            } else {
                setCommitted(data);
                setPreview(null);
                queryClient.invalidateQueries({ queryKey: ['attendance'] });
            }
        } catch (requestError) {
            setError(requestError.message);
        } finally {
            setBusy(false);
        }
    }

    function reset() {
        setFile(null);
        setPreview(null);
        setCommitted(null);
        setError(null);
        if (fileInput.current) fileInput.current.value = '';
    }

    return (
        <Card title="Import a daily time record">
            <div className="p-4 space-y-4">
                <p className="text-[0.8125rem] text-ink-45">
                    Accepts .csv, .tsv, .txt and .xlsx exports. Columns are detected from the
                    headers, and both layouts are understood: one row per day with in and out
                    columns, or one row per punch.
                </p>

                {error && <Alert>{error}</Alert>}

                {committed ? (
                    <>
                        <Alert tone="info" title="Import complete">
                            {committed.daysApplied} day{committed.daysApplied === 1 ? '' : 's'} written
                            from {committed.linesRead} line{committed.linesRead === 1 ? '' : 's'}.
                        </Alert>
                        <Summary result={committed} />
                        <div className="flex gap-2">
                            <Button variant="secondary" onClick={reset}>Import another file</Button>
                            <Button variant="secondary" onClick={onClose}>Done</Button>
                        </div>
                    </>
                ) : (
                    <>
                        <input
                            ref={fileInput}
                            type="file"
                            accept=".csv,.tsv,.txt,.xlsx"
                            onChange={event => {
                                setFile(event.target.files?.[0] ?? null);
                                setPreview(null);
                            }}
                            className="block w-full text-sm file:mr-3 file:h-9 file:px-3 file:rounded-sm
                                       file:border file:border-line file:bg-white file:text-sm
                                       file:cursor-pointer hover:file:bg-paper"
                        />

                        {preview && <Summary result={preview} />}

                        {preview?.dateOrderIsAmbiguous && (
                            <Alert tone="warn" title="Check the dates before importing">
                                Every date in this file reads both as day-first and month-first.
                                It has been read as <strong>{preview.dateFormatUsed}</strong>. If
                                that is wrong, the attendance will land in the wrong month.
                            </Alert>
                        )}

                        <div className="flex flex-wrap gap-2">
                            <Button variant="secondary" onClick={() => send(true)}
                                disabled={!file || busy}>
                                <Upload size={15} />
                                {busy && !preview ? 'Reading…' : 'Preview'}
                            </Button>

                            <Button onClick={() => send(false)}
                                disabled={!preview || busy || preview.daysApplied === 0}>
                                {busy ? 'Importing…' : `Import ${preview?.daysApplied ?? 0} day${preview?.daysApplied === 1 ? '' : 's'}`}
                            </Button>

                            <Button variant="ghost" onClick={onClose}>Cancel</Button>
                        </div>
                    </>
                )}
            </div>
        </Card>
    );
}

function Summary({ result }) {
    return (
        <div className="space-y-3">
            <div className="flex flex-wrap gap-2">
                <Badge tone="info">{result.layout === 'PunchLog' ? 'Punch log' : 'One row per day'}</Badge>
                <Badge tone={result.dateOrderIsAmbiguous ? 'warn' : 'neutral'}>
                    Dates: {result.dateFormatUsed}
                </Badge>
                {result.dryRun && <Badge tone="warn">Preview — nothing written</Badge>}
            </div>

            <dl className="grid grid-cols-2 sm:grid-cols-4 gap-px bg-line border border-line rounded-sm overflow-hidden">
                <Stat label="Lines read" value={result.linesRead} />
                <Stat label="Days found" value={result.daysParsed} />
                <Stat label={result.dryRun ? 'Would write' : 'Written'} value={result.daysApplied} />
                <Stat label="Skipped" value={result.daysSkippedNoRecord + result.daysSkippedLocked}
                    tone={result.daysSkippedNoRecord + result.daysSkippedLocked > 0 ? 'warn' : null} />
            </dl>

            {result.unmatchedEmployees?.length > 0 && (
                <Alert tone="warn" title="No employee matches these numbers">
                    <p className="mt-1 font-mono text-[0.8125rem]">
                        {result.unmatchedEmployees.join(', ')}
                    </p>
                    <p className="mt-1.5">
                        Their rows were skipped. Fix the employee numbers in the file, or add
                        the employees, then import again.
                    </p>
                </Alert>
            )}

            {result.issues?.length > 0 && (
                <details className="border border-line rounded-sm">
                    <summary className="px-3 py-2 text-sm cursor-pointer">
                        {result.issues.length} row{result.issues.length === 1 ? '' : 's'} needed attention
                    </summary>
                    <ul className="border-t border-line-soft divide-y divide-line-soft max-h-64 overflow-y-auto">
                        {result.issues.map((issue, index) => (
                            <li key={index} className="px-3 py-2 text-[0.8125rem]">
                                <span className="font-mono text-ink-45">line {issue.line}</span>
                                {issue.field && <span className="ml-2 text-ink-45">{issue.field}</span>}
                                {issue.value && <span className="ml-2 font-mono">“{issue.value}”</span>}
                                <p className="text-ink-70">{issue.problem}</p>
                            </li>
                        ))}
                    </ul>
                </details>
            )}
        </div>
    );
}

function Stat({ label, value, tone }) {
    return (
        <div className="bg-card px-3 py-2">
            <dt className="eyebrow">{label}</dt>
            <dd className={'mt-0.5 text-[0.9375rem] tabular-nums ' + (tone === 'warn' ? 'text-amber' : '')}>
                {value}
            </dd>
        </div>
    );
}
