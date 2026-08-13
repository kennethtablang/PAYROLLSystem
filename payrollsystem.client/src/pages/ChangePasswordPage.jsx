import { useState } from 'react';
import { useNavigate } from 'react-router';
import { authApi } from '../api/client';
import { useAuth } from '../auth/authContext';
import { Alert, Button, Card, Field, Input } from '../components/ui';

export default function ChangePasswordPage() {
    const { user, signOut } = useAuth();
    const navigate = useNavigate();

    const [current, setCurrent] = useState('');
    const [next, setNext] = useState('');
    const [confirm, setConfirm] = useState('');
    const [error, setError] = useState(null);
    const [submitting, setSubmitting] = useState(false);

    const mismatch = confirm.length > 0 && next !== confirm;

    async function handleSubmit(event) {
        event.preventDefault();
        setError(null);

        if (next !== confirm) {
            setError('The two new passwords do not match.');
            return;
        }

        setSubmitting(true);

        try {
            await authApi.changePassword(current, next);

            // The server ends every session on a password change, this one included.
            await signOut();
            navigate('/login', { replace: true });
        } catch (submitError) {
            setError(describe(submitError));
            setSubmitting(false);
        }
    }

    return (
        <div className="max-w-lg">
            <h1 className="text-xl font-semibold tracking-tight">Change password</h1>
            <p className="mt-1.5 text-ink-70 text-[0.9375rem]">
                {user?.mustChangePassword
                    ? 'This account still uses the password it was set up with. Choose your own before continuing.'
                    : 'You will be signed out on every device once the password changes.'}
            </p>

            <Card className="mt-6">
                <form onSubmit={handleSubmit} className="p-4 space-y-5" noValidate>
                    {error && <Alert>{error}</Alert>}

                    <Field label="Current password">
                        <Input
                            type="password"
                            value={current}
                            onChange={event => setCurrent(event.target.value)}
                            autoComplete="current-password"
                            required
                        />
                    </Field>

                    <Field
                        label="New password"
                        hint="At least 10 characters, with an uppercase letter, a lowercase letter, a digit and a symbol."
                    >
                        <Input
                            type="password"
                            value={next}
                            onChange={event => setNext(event.target.value)}
                            autoComplete="new-password"
                            required
                        />
                    </Field>

                    <Field
                        label="Confirm new password"
                        error={mismatch ? 'This does not match the new password.' : null}
                    >
                        <Input
                            type="password"
                            value={confirm}
                            onChange={event => setConfirm(event.target.value)}
                            autoComplete="new-password"
                            invalid={mismatch}
                            required
                        />
                    </Field>

                    <div className="flex gap-2 pt-1">
                        <Button type="submit" disabled={submitting || mismatch || !current || !next}>
                            {submitting ? 'Saving…' : 'Change password'}
                        </Button>
                        {!user?.mustChangePassword && (
                            <Button type="button" variant="secondary" onClick={() => navigate(-1)}>
                                Cancel
                            </Button>
                        )}
                    </div>
                </form>
            </Card>
        </div>
    );
}

function describe(error) {
    // Identity returns one problem entry per unmet rule; show them all at once
    // rather than making the user discover them one save at a time.
    const errors = error.problem?.errors;

    if (errors) {
        return Object.values(errors).flat().join(' ');
    }

    return error.message;
}
