import { useCallback, useEffect, useMemo, useState } from 'react';
import { authApi, setAccessToken, setSessionLostHandler } from '../api/client';
import { AuthContext, BACK_OFFICE_ROLES } from './authContext';

export function AuthProvider({ children }) {
    const [user, setUser] = useState(null);
    const [status, setStatus] = useState('restoring');

    const clearSession = useCallback(() => {
        setAccessToken(null);
        setUser(null);
        setStatus('signedOut');
    }, []);

    // A refresh that fails anywhere in the app ends the session here, so every
    // screen reacts to it the same way.
    useEffect(() => {
        setSessionLostHandler(clearSession);
        return () => setSessionLostHandler(null);
    }, [clearSession]);

    // The access token is in memory, so a reload has nothing to resume from.
    // The refresh cookie survives, which is what makes the session durable.
    useEffect(() => {
        let cancelled = false;

        (async () => {
            const session = await authApi.restore();
            if (cancelled) return;

            if (session?.user) {
                setUser(session.user);
                setStatus('signedIn');
            } else {
                setStatus('signedOut');
            }
        })();

        return () => { cancelled = true; };
    }, []);

    const signIn = useCallback(async (userName, password) => {
        const session = await authApi.login(userName, password);
        setAccessToken(session.accessToken);
        setUser(session.user);
        setStatus('signedIn');
        return session.user;
    }, []);

    const signOut = useCallback(async () => {
        try {
            await authApi.logout();
        } finally {
            clearSession();
        }
    }, [clearSession]);

    const refreshProfile = useCallback(async () => {
        const profile = await authApi.me();
        setUser(profile);
        return profile;
    }, []);

    const value = useMemo(() => ({
        user,
        status,
        isSignedIn: status === 'signedIn',
        signIn,
        signOut,
        refreshProfile,
        hasRole: (...roles) => roles.some(role => user?.roles?.includes(role)),
        canAccessAllEmployees: BACK_OFFICE_ROLES.some(role => user?.roles?.includes(role))
    }), [user, status, signIn, signOut, refreshProfile]);

    return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
