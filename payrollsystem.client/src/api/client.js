const BASE = '/api/v1';

/*
  The access token lives in memory only. Putting it in localStorage would make it
  readable by any injected script; the refresh token that restores a session after
  reload is an HttpOnly cookie the page cannot touch.
*/
let accessToken = null;
let onSessionLost = null;

export function setAccessToken(token) {
    accessToken = token;
}

export function getAccessToken() {
    return accessToken;
}

export function setSessionLostHandler(handler) {
    onSessionLost = handler;
}

export class ApiError extends Error {
    constructor(message, status, problem) {
        super(message);
        this.name = 'ApiError';
        this.status = status;
        this.problem = problem;
    }
}

async function parseBody(response) {
    if (response.status === 204) return null;

    const type = response.headers.get('content-type') ?? '';
    if (!type.includes('json')) return null;

    try {
        return await response.json();
    } catch {
        return null;
    }
}

function messageFor(response, body) {
    if (body?.detail) return body.detail;
    if (body?.title) return body.title;
    if (response.status === 429) return 'Too many attempts. Wait a minute and try again.';
    if (response.status >= 500) return 'The server could not complete that request.';
    return `Request failed (${response.status}).`;
}

async function send(path, { method = 'GET', body, signal, skipAuth = false } = {}) {
    const headers = {};
    if (body !== undefined) headers['Content-Type'] = 'application/json';
    if (accessToken && !skipAuth) headers.Authorization = `Bearer ${accessToken}`;

    return fetch(`${BASE}${path}`, {
        method,
        headers,
        signal,
        body: body === undefined ? undefined : JSON.stringify(body)
    });
}

/**
 * A single in-flight refresh shared by every caller, so a burst of concurrent
 * 401s produces one refresh rather than a stampede that would trip rotation
 * detection and log the user out.
 */
let refreshInFlight = null;

async function refreshSession() {
    refreshInFlight ??= (async () => {
        try {
            const response = await send('/auth/refresh', { method: 'POST', skipAuth: true });
            if (!response.ok) return null;

            const data = await parseBody(response);
            accessToken = data?.accessToken ?? null;
            return data;
        } finally {
            refreshInFlight = null;
        }
    })();

    return refreshInFlight;
}

export async function api(path, options = {}) {
    let response = await send(path, options);

    // One transparent retry: the access token is short-lived by design, so an
    // expired token during normal use is expected rather than exceptional.
    if (response.status === 401 && !options.skipAuth && !options.isRetry) {
        const refreshed = await refreshSession();

        if (refreshed) {
            response = await send(path, { ...options, isRetry: true });
        } else {
            onSessionLost?.();
            throw new ApiError('Your session has ended. Sign in again.', 401, null);
        }
    }

    const data = await parseBody(response);

    if (!response.ok) {
        throw new ApiError(messageFor(response, data), response.status, data);
    }

    return data;
}

export const authApi = {
    login: (userName, password) =>
        api('/auth/login', { method: 'POST', body: { userName, password }, skipAuth: true }),

    /** Restores a session on page load from the refresh cookie alone. */
    restore: () => refreshSession(),

    logout: () => api('/auth/logout', { method: 'POST', skipAuth: true }),

    me: () => api('/auth/me'),

    changePassword: (currentPassword, newPassword) =>
        api('/auth/change-password', {
            method: 'POST',
            body: { currentPassword, newPassword }
        })
};
