/*
  The shared primitives every screen is built from. Kept deliberately small —
  a payroll system needs consistency in how a figure, a state and an action look
  far more than it needs a broad component library.
*/

export function Button({
    variant = 'primary',
    size = 'md',
    className = '',
    children,
    ...props
}) {
    const base =
        'inline-flex items-center justify-center gap-2 font-medium rounded-sm ' +
        'transition-colors disabled:opacity-50 disabled:cursor-not-allowed';

    const variants = {
        primary: 'bg-vault text-white hover:bg-vault-lift',
        secondary: 'bg-white text-ink border border-line hover:bg-paper',
        ghost: 'text-ink-70 hover:text-ink hover:bg-line-soft',
        danger: 'bg-flag text-white hover:brightness-110'
    };

    const sizes = {
        sm: 'h-8 px-3 text-sm',
        md: 'h-10 px-4 text-sm',
        lg: 'h-11 px-5 text-[0.9375rem]'
    };

    return (
        <button className={`${base} ${variants[variant]} ${sizes[size]} ${className}`} {...props}>
            {children}
        </button>
    );
}

export function Field({ label, hint, error, children }) {
    return (
        <label className="block">
            <span className="eyebrow block mb-1.5">{label}</span>
            {children}
            {error
                ? <span className="mt-1.5 block text-sm text-flag">{error}</span>
                : hint
                    ? <span className="mt-1.5 block text-sm text-ink-45">{hint}</span>
                    : null}
        </label>
    );
}

export function Input({ className = '', invalid = false, ...props }) {
    return (
        <input
            className={
                'w-full h-10 px-3 bg-white rounded-sm border text-[0.9375rem] ' +
                'placeholder:text-ink-25 transition-colors ' +
                (invalid ? 'border-flag ' : 'border-line hover:border-ink-25 ') +
                className
            }
            {...props}
        />
    );
}

/** Money, always right-aligned on tabular figures so columns line up on the digit. */
export function Peso({ value, className = '', showSign = false }) {
    const amount = Number(value ?? 0);
    const formatted = amount.toLocaleString('en-PH', {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2
    });

    return (
        <span className={`figure tabular-nums ${className}`}>
            {showSign && amount > 0 ? '+' : ''}₱{formatted}
        </span>
    );
}

const TONES = {
    neutral: 'bg-line-soft text-ink-70',
    info: 'bg-vault-wash text-vault',
    good: 'bg-peso-wash text-peso',
    warn: 'bg-amber-wash text-amber',
    bad: 'bg-flag-wash text-flag'
};

export function Badge({ tone = 'neutral', children, className = '' }) {
    return (
        <span
            className={
                'inline-flex items-center h-5 px-2 rounded-sm text-[0.6875rem] ' +
                `font-semibold uppercase tracking-wider ${TONES[tone]} ${className}`
            }
        >
            {children}
        </span>
    );
}

export function Card({ title, action, children, className = '' }) {
    return (
        <section className={`bg-card border border-line rounded-sm ${className}`}>
            {(title || action) && (
                <header className="flex items-center justify-between px-4 h-12 border-b border-line-soft">
                    <h2 className="text-[0.9375rem] font-semibold text-ink">{title}</h2>
                    {action}
                </header>
            )}
            {children}
        </section>
    );
}

export function Alert({ tone = 'bad', title, children }) {
    const tones = {
        bad: 'bg-flag-wash border-flag/25 text-flag',
        warn: 'bg-amber-wash border-amber/25 text-amber',
        info: 'bg-vault-wash border-vault/20 text-vault'
    };

    return (
        <div className={`border rounded-sm px-3 py-2.5 text-sm ${tones[tone]}`} role="alert">
            {title && <p className="font-semibold">{title}</p>}
            {children}
        </div>
    );
}
