import { createContext, useContext } from 'react';

export const ROLES = {
    admin: 'Admin',
    hr: 'HRManager',
    payroll: 'PayrollOfficer',
    employee: 'Employee'
};

/** Roles allowed to see any employee's data rather than only their own. */
export const BACK_OFFICE_ROLES = [ROLES.admin, ROLES.hr, ROLES.payroll];

export const AuthContext = createContext(null);

export function useAuth() {
    const context = useContext(AuthContext);

    if (!context) {
        throw new Error('useAuth must be used inside an AuthProvider.');
    }

    return context;
}
