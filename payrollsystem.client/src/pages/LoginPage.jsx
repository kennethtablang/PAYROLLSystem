import { useState } from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router';
import { useAuth } from '../auth/authContext';
import Guilloche from '../components/Guilloche';
import { Alert, Button, Field, Input } from '../components/ui';

export default function LoginPage() {
    const { signIn, isSignedIn, status } = useAuth();
    const navigate = useNavigate();
    const location = useLocation();

    const [userName, setUserName] = useState('');
    const [password, setPassword] = useState('');
    const [error, setError] = useState(null);
    const [submitting, setSubmitting] = useState(false);

    if (status === 'restoring') {
        return <div className="min-h-svh bg-paper" />;
    }

    if (isSignedIn) {
        return <Navigate to={location.state?.from ?? '/'} replace />;
    }

    async function handleSubmit(event) {
        event.preventDefault();
        setError(null);
        setSubmitting(true);

        try {
            const user = await signIn(userName, password);
            navigate(user.mustChangePassword ? '/change-password' : (location.state?.from ?? '/'), {
                replace: true
            });
        } catch (submitError) {
            setError(submitError.message);
            setSubmitting(false);
        }
    }

    return (
        <div className="min-h-svh grid lg:grid-cols-[1.1fr_1fr]">
            {/* Brand panel — the engraved mark of a system that moves money. */}
            <aside className="relative hidden lg:flex flex-col justify-between overflow-hidden bg-rail p-10 text-white">
                <Guilloche
                    className="pointer-events-none absolute -right-24 top-1/2 -translate-y-1/2 h-[42rem] w-[42rem] text-vault-lift/45"
                />

                <div className="relative">
                    <Mark />
                </div>

                <div className="relative max-w-md">
                    <p className="text-[1.75rem] leading-tight font-medium">
                        Every peso on a payslip traces back to the hours that earned it.
                    </p>
                    <p className="mt-4 text-white/55 text-[0.9375rem] leading-relaxed">
                        Attendance, statutory contributions and withholding tax, computed
                        per cutoff and itemised line by line.
                    </p>
                </div>

                <dl className="relative grid grid-cols-3 gap-6 border-t border-white/12 pt-6 text-white/70">
                    {[
                        ['Contributions', 'SSS · PhilHealth · Pag-IBIG'],
                        ['Withholding', 'BIR, TRAIN schedule'],
                        ['Premiums', 'DOLE holiday and overtime']
                    ].map(([term, detail]) => (
                        <div key={term}>
                            <dt className="eyebrow text-white/40">{term}</dt>
                            <dd className="mt-1 text-[0.8125rem] leading-snug">{detail}</dd>
                        </div>
                    ))}
                </dl>
            </aside>

            <main className="flex items-center justify-center px-6 py-12">
                <div className="w-full max-w-sm">
                    <div className="lg:hidden mb-10 text-ink">
                        <Mark dark />
                    </div>

                    <h1 className="text-2xl font-semibold tracking-tight">Sign in</h1>
                    <p className="mt-1.5 text-ink-70 text-[0.9375rem]">
                        Use the account your administrator issued you.
                    </p>

                    <form onSubmit={handleSubmit} className="mt-8 space-y-5" noValidate>
                        {error && <Alert>{error}</Alert>}

                        <Field label="Username">
                            <Input
                                value={userName}
                                onChange={event => setUserName(event.target.value)}
                                autoComplete="username"
                                autoFocus
                                required
                                invalid={Boolean(error)}
                            />
                        </Field>

                        <Field label="Password">
                            <Input
                                type="password"
                                value={password}
                                onChange={event => setPassword(event.target.value)}
                                autoComplete="current-password"
                                required
                                invalid={Boolean(error)}
                            />
                        </Field>

                        <Button
                            type="submit"
                            size="lg"
                            className="w-full"
                            disabled={submitting || !userName || !password}
                        >
                            {submitting ? 'Signing in…' : 'Sign in'}
                        </Button>
                    </form>

                    <p className="mt-8 text-[0.8125rem] text-ink-45 leading-relaxed">
                        Five failed attempts lock the account for 15 minutes. If you are
                        locked out, your administrator can reset it.
                    </p>
                </div>
            </main>
        </div>
    );
}

function Mark({ dark = false }) {
    return (
        <div className="flex items-center gap-2.5">
            <span
                className={
                    'grid h-8 w-8 place-items-center rounded-sm font-mono text-[1.05rem] font-medium ' +
                    (dark ? 'bg-vault text-white' : 'bg-white/10 text-white ring-1 ring-white/20')
                }
            >
                ₱
            </span>
            <span className="text-[0.9375rem] font-semibold tracking-tight">
                Payroll
                <span className={dark ? 'text-ink-45' : 'text-white/45'}> · Philippines</span>
            </span>
        </div>
    );
}
