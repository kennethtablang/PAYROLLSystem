import { Navigate, Outlet, useLocation } from 'react-router';
import { useAuth } from '../auth/authContext';

/**
 * Client-side gating is a navigation convenience, not a security boundary — the
 * API enforces the same rules on every request. It exists so users are not sent
 * to screens that would only fail.
 */
export default function ProtectedRoute({ roles }) {
    const { isSignedIn, status, user, hasRole } = useAuth();
    const location = useLocation();

    if (status === 'restoring') {
        return (
            <div className="min-h-svh grid place-items-center text-ink-45 text-sm">
                Restoring your session…
            </div>
        );
    }

    if (!isSignedIn) {
        return <Navigate to="/login" replace state={{ from: location.pathname }} />;
    }

    // A bootstrap password is a live credential until it is replaced, so nothing
    // else in the app opens until it has been.
    if (user?.mustChangePassword && location.pathname !== '/change-password') {
        return <Navigate to="/change-password" replace />;
    }

    if (roles && !hasRole(...roles)) {
        return <NotAuthorized />;
    }

    return <Outlet />;
}

function NotAuthorized() {
    return (
        <div className="max-w-md py-12">
            <p className="eyebrow">403</p>
            <h1 className="mt-2 text-xl font-semibold tracking-tight">
                This section is not open to your role.
            </h1>
            <p className="mt-2 text-ink-70 text-[0.9375rem]">
                If you need access, ask an administrator to change your role.
            </p>
        </div>
    );
}
