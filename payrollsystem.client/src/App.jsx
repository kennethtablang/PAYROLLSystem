import { BrowserRouter, Navigate, Route, Routes } from 'react-router';
import { AuthProvider } from './auth/AuthProvider';
import { ROLES } from './auth/authContext';
import AppShell from './layouts/AppShell';
import ProtectedRoute from './routes/ProtectedRoute';
import LoginPage from './pages/LoginPage';
import DashboardPage from './pages/DashboardPage';
import ChangePasswordPage from './pages/ChangePasswordPage';
import EmployeeListPage from './pages/employees/EmployeeListPage';
import EmployeeDetailPage from './pages/employees/EmployeeDetailPage';
import EmployeeFormPage from './pages/employees/EmployeeFormPage';
import OrganizationPage from './pages/OrganizationPage';
import AttendancePage from './pages/AttendancePage';
import LeavePage from './pages/LeavePage';
import HolidaysPage from './pages/HolidaysPage';

/** Stands in for a section until its phase builds it out. */
function Placeholder({ title, phase }) {
    return (
        <div className="max-w-md py-8">
            <p className="eyebrow">{phase}</p>
            <h1 className="mt-2 text-xl font-semibold tracking-tight">{title}</h1>
            <p className="mt-2 text-ink-70 text-[0.9375rem]">
                Not built yet. The navigation and access rules for this section are in place.
            </p>
        </div>
    );
}

export default function App() {
    return (
        <BrowserRouter>
            <AuthProvider>
                <Routes>
                    <Route path="/login" element={<LoginPage />} />

                    <Route element={<ProtectedRoute />}>
                        <Route path="/change-password" element={<ChangePasswordPage />} />
                    </Route>

                    <Route element={<ProtectedRoute />}>
                        <Route element={<AppShell />}>
                            <Route index element={<DashboardPage />} />
                            <Route path="leave" element={<LeavePage />} />

                            <Route element={<ProtectedRoute roles={[ROLES.admin, ROLES.hr, ROLES.payroll]} />}>
                                <Route path="employees" element={<EmployeeListPage />} />
                                <Route path="employees/new" element={<EmployeeFormPage />} />
                                <Route path="employees/:id" element={<EmployeeDetailPage />} />
                                <Route path="employees/:id/edit" element={<EmployeeFormPage />} />
                                <Route path="organization" element={<OrganizationPage />} />
                            </Route>

                            <Route element={<ProtectedRoute roles={[ROLES.admin, ROLES.hr]} />}>
                                <Route path="attendance" element={<AttendancePage />} />
                                <Route path="holidays" element={<HolidaysPage />} />
                            </Route>

                            <Route element={<ProtectedRoute roles={[ROLES.admin, ROLES.payroll]} />}>
                                <Route path="loans" element={<Placeholder title="Loans" phase="Phase 7" />} />
                                <Route path="payroll" element={<Placeholder title="Payroll" phase="Phase 6" />} />
                            </Route>

                            <Route element={<ProtectedRoute roles={[ROLES.admin]} />}>
                                <Route path="settings" element={<Placeholder title="Settings" phase="Phase 9" />} />
                            </Route>
                        </Route>
                    </Route>

                    <Route path="*" element={<Navigate to="/" replace />} />
                </Routes>
            </AuthProvider>
        </BrowserRouter>
    );
}
