import { NavLink, Outlet, useNavigate } from 'react-router';
import {
    Building2, CalendarClock, CalendarDays, ChevronDown, FileSpreadsheet, HandCoins,
    LayoutDashboard, LogOut, Settings, Users, Wallet
} from 'lucide-react';
import { useState } from 'react';
import { ROLES, useAuth } from '../auth/authContext';
import { Badge } from '../components/ui';

const NAV = [
    { to: '/', label: 'Dashboard', icon: LayoutDashboard, end: true },
    { to: '/employees', label: 'Employees', icon: Users, roles: [ROLES.admin, ROLES.hr, ROLES.payroll] },
    { to: '/organization', label: 'Organization', icon: Building2, roles: [ROLES.admin, ROLES.hr, ROLES.payroll] },
    { to: '/attendance', label: 'Attendance', icon: CalendarClock, roles: [ROLES.admin, ROLES.hr] },
    { to: '/holidays', label: 'Holidays', icon: CalendarDays, roles: [ROLES.admin, ROLES.hr] },
    { to: '/leave', label: 'Leave', icon: FileSpreadsheet },
    { to: '/loans', label: 'Loans', icon: HandCoins, roles: [ROLES.admin, ROLES.payroll] },
    { to: '/payroll', label: 'Payroll', icon: Wallet, roles: [ROLES.admin, ROLES.payroll] },
    { to: '/settings', label: 'Settings', icon: Settings, roles: [ROLES.admin] }
];

export default function AppShell() {
    const { user, hasRole } = useAuth();
    const visible = NAV.filter(item => !item.roles || hasRole(...item.roles));

    return (
        <div className="min-h-svh grid lg:grid-cols-[15rem_1fr]">
            <nav className="hidden lg:flex flex-col bg-rail text-white/70">
                <div className="flex items-center gap-2.5 h-14 px-4 border-b border-white/8">
                    <span className="grid h-7 w-7 place-items-center rounded-sm bg-white/10 ring-1 ring-white/15 font-mono text-white">
                        ₱
                    </span>
                    <span className="text-sm font-semibold tracking-tight text-white">Payroll</span>
                </div>

                <ul className="flex-1 p-2 space-y-0.5">
                    {visible.map(({ to, label, icon: Icon, end }) => (
                        <li key={to}>
                            <NavLink
                                to={to}
                                end={end}
                                className={({ isActive }) =>
                                    'flex items-center gap-2.5 h-9 px-2.5 rounded-sm text-sm transition-colors ' +
                                    (isActive
                                        ? 'bg-rail-lift text-white font-medium'
                                        : 'hover:bg-white/5 hover:text-white')
                                }
                            >
                                <Icon size={16} strokeWidth={1.75} />
                                {label}
                            </NavLink>
                        </li>
                    ))}
                </ul>

                <div className="p-3 border-t border-white/8">
                    <p className="eyebrow text-white/35">Signed in as</p>
                    <p className="mt-1 text-sm text-white truncate">{user?.fullName}</p>
                    <p className="text-[0.75rem] text-white/45">{user?.roles?.join(' · ')}</p>
                </div>
            </nav>

            <div className="flex flex-col min-w-0">
                <TopBar />
                <main className="flex-1 p-5 lg:p-6">
                    <Outlet />
                </main>
            </div>
        </div>
    );
}

function TopBar() {
    const { user, signOut } = useAuth();
    const navigate = useNavigate();
    const [menuOpen, setMenuOpen] = useState(false);

    return (
        <header className="sticky top-0 z-20 flex items-center justify-between gap-4 h-14 px-4 lg:px-6 bg-card border-b border-line">
            <PeriodStrip />

            <div className="relative">
                <button
                    onClick={() => setMenuOpen(open => !open)}
                    className="flex items-center gap-2 h-9 pl-2 pr-2.5 rounded-sm hover:bg-line-soft transition-colors"
                    aria-expanded={menuOpen}
                    aria-haspopup="menu"
                >
                    <span className="grid h-6 w-6 place-items-center rounded-sm bg-vault text-white text-[0.6875rem] font-semibold">
                        {initials(user?.fullName)}
                    </span>
                    <span className="hidden sm:inline text-sm">{user?.fullName}</span>
                    <ChevronDown size={14} className="text-ink-45" />
                </button>

                {menuOpen && (
                    <>
                        <div className="fixed inset-0 z-10" onClick={() => setMenuOpen(false)} />
                        <div
                            role="menu"
                            className="absolute right-0 z-20 mt-1 w-52 bg-card border border-line rounded-sm shadow-lg py-1"
                        >
                            <button
                                role="menuitem"
                                onClick={() => { setMenuOpen(false); navigate('/change-password'); }}
                                className="w-full text-left px-3 py-2 text-sm hover:bg-line-soft"
                            >
                                Change password
                            </button>
                            <button
                                role="menuitem"
                                onClick={() => { setMenuOpen(false); signOut(); }}
                                className="w-full flex items-center gap-2 px-3 py-2 text-sm text-flag hover:bg-flag-wash"
                            >
                                <LogOut size={14} />
                                Sign out
                            </button>
                        </div>
                    </>
                )}
            </div>
        </header>
    );
}

/**
 * The cutoff the company is currently inside. Payroll work is organised entirely
 * around this, so it stays on screen rather than living on the payroll page.
 * Wired to real pay periods in Phase 6.
 */
function PeriodStrip() {
    const today = new Date();
    const inFirstHalf = today.getDate() <= 15;

    const start = inFirstHalf
        ? new Date(today.getFullYear(), today.getMonth(), 1)
        : new Date(today.getFullYear(), today.getMonth(), 16);

    const end = inFirstHalf
        ? new Date(today.getFullYear(), today.getMonth(), 15)
        : new Date(today.getFullYear(), today.getMonth() + 1, 0);

    const format = date =>
        date.toLocaleDateString('en-PH', { month: 'short', day: 'numeric' });

    return (
        <div className="flex items-center gap-3 min-w-0">
            <span className="eyebrow hidden sm:inline">Cutoff</span>
            <span className="font-mono text-sm tabular-nums truncate">
                {format(start)} – {format(end)}
            </span>
            <Badge tone="info">{inFirstHalf ? 'Period 1' : 'Period 2'}</Badge>
        </div>
    );
}

function initials(name) {
    if (!name) return '—';
    return name.split(' ').filter(Boolean).slice(0, 2).map(part => part[0]).join('').toUpperCase();
}
