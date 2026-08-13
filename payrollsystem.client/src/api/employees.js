import { api } from './client';

function toQueryString(params) {
    const search = new URLSearchParams();

    for (const [key, value] of Object.entries(params)) {
        if (value !== undefined && value !== null && value !== '') {
            search.set(key, value);
        }
    }

    const query = search.toString();
    return query ? `?${query}` : '';
}

export const employeesApi = {
    list: params => api(`/employees${toQueryString(params)}`),
    get: id => api(`/employees/${id}`),
    create: body => api('/employees', { method: 'POST', body }),
    update: (id, body) => api(`/employees/${id}`, { method: 'PUT', body }),
    separate: (id, body) => api(`/employees/${id}/separate`, { method: 'POST', body }),
    reinstate: id => api(`/employees/${id}/reinstate`, { method: 'POST' })
};

export const orgApi = {
    departments: (includeInactive = false) =>
        api(`/departments${toQueryString({ includeInactive })}`),
    createDepartment: body => api('/departments', { method: 'POST', body }),
    updateDepartment: (id, body) => api(`/departments/${id}`, { method: 'PUT', body }),
    deactivateDepartment: id => api(`/departments/${id}`, { method: 'DELETE' }),

    positions: (includeInactive = false) =>
        api(`/positions${toQueryString({ includeInactive })}`),
    createPosition: body => api('/positions', { method: 'POST', body }),
    updatePosition: (id, body) => api(`/positions/${id}`, { method: 'PUT', body }),
    deactivatePosition: id => api(`/positions/${id}`, { method: 'DELETE' }),

    workSchedules: () => api('/work-schedules')
};

export const EMPLOYMENT_STATUSES = [
    'Probationary', 'Regular', 'Contractual', 'ProjectBased', 'PartTime', 'Seasonal', 'Consultant'
];

export const PAY_TYPES = ['Monthly', 'Daily', 'Hourly'];
export const PAY_FREQUENCIES = ['Monthly', 'SemiMonthly', 'Weekly', 'Daily'];
export const SEXES = ['Male', 'Female'];
export const CIVIL_STATUSES = ['Single', 'Married', 'Widowed', 'Separated', 'Divorced'];

/** Turns PascalCase enum names into something readable without a lookup table per enum. */
export function humanize(value) {
    if (!value) return '';
    return value.replace(/([a-z])([A-Z])/g, '$1 $2');
}
