import { api } from './client';

function qs(params) {
    const search = new URLSearchParams();

    for (const [key, value] of Object.entries(params)) {
        if (value !== undefined && value !== null && value !== '') {
            search.set(key, value);
        }
    }

    const query = search.toString();
    return query ? `?${query}` : '';
}

export const attendanceApi = {
    list: params => api(`/attendance${qs(params)}`),
    summary: params => api(`/attendance/summary${qs(params)}`),
    update: (id, body) => api(`/attendance/${id}`, { method: 'PUT', body }),
    generate: body => api('/attendance/generate', { method: 'POST', body })
};

export const overtimeApi = {
    list: params => api(`/overtime-requests${qs(params)}`),
    file: body => api('/overtime-requests', { method: 'POST', body }),
    decide: (id, body) => api(`/overtime-requests/${id}/decide`, { method: 'POST', body })
};

export const leaveApi = {
    types: () => api('/leave-types'),
    balances: params => api(`/leave-balances${qs(params)}`),
    accrue: body => api('/leave-balances/accrue', { method: 'POST', body }),
    adjust: (id, body) => api(`/leave-balances/${id}/adjust`, { method: 'POST', body }),
    requests: params => api(`/leave-requests${qs(params)}`),
    file: body => api('/leave-requests', { method: 'POST', body }),
    decide: (id, body) => api(`/leave-requests/${id}/decide`, { method: 'POST', body }),
    cancel: id => api(`/leave-requests/${id}/cancel`, { method: 'POST' })
};

export const holidaysApi = {
    list: year => api(`/holidays${qs({ year })}`),
    create: body => api('/holidays', { method: 'POST', body }),
    remove: id => api(`/holidays/${id}`, { method: 'DELETE' })
};

/** "08:00:00" ⇄ "08:00" — the API speaks TimeOnly, inputs speak HH:mm. */
export const toInputTime = value => (value ? value.slice(0, 5) : '');
export const toApiTime = value => (value ? `${value}:00` : null);

export function monthRange(year, month) {
    const pad = n => String(n).padStart(2, '0');
    const lastDay = new Date(year, month, 0).getDate();

    return {
        from: `${year}-${pad(month)}-01`,
        to: `${year}-${pad(month)}-${pad(lastDay)}`
    };
}

export const STATUS_TONES = {
    Present: 'good',
    Absent: 'bad',
    OnLeave: 'info',
    Holiday: 'warn',
    RestDay: 'neutral',
    HalfDay: 'warn',
    Suspended: 'neutral',
    Pending: 'warn',
    Approved: 'good',
    Rejected: 'bad',
    Cancelled: 'neutral'
};
