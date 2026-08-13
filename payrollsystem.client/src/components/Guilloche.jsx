import { useMemo } from 'react';

/**
 * A guilloché rosette — the fine interlaced line work engraved on banknotes and
 * stock certificates. Drawn parametrically rather than shipped as an asset, and
 * used once, on sign-in, as the mark of a system that handles money.
 */
export default function Guilloche({
    size = 520,
    rings = 5,
    petals = 11,
    className = ''
}) {
    const paths = useMemo(() => {
        const centre = size / 2;
        const built = [];

        for (let ring = 0; ring < rings; ring += 1) {
            const outer = (size * 0.42) * (1 - ring * 0.11);
            const inner = outer * 0.56;
            const points = [];

            // A hypotrochoid: the classic spirograph curve that produces the
            // interference pattern engravers used to make forgery hard.
            for (let step = 0; step <= 720; step += 1) {
                const t = (step * Math.PI) / 180;
                const k = petals + ring;
                const x = centre + (outer - inner) * Math.cos(t) + inner * Math.cos(((outer - inner) / inner) * t * (k / 10));
                const y = centre + (outer - inner) * Math.sin(t) - inner * Math.sin(((outer - inner) / inner) * t * (k / 10));
                points.push(`${x.toFixed(2)},${y.toFixed(2)}`);
            }

            built.push({ d: `M${points.join('L')}Z`, opacity: 0.5 - ring * 0.07 });
        }

        return built;
    }, [size, rings, petals]);

    return (
        <svg
            viewBox={`0 0 ${size} ${size}`}
            className={className}
            role="presentation"
            aria-hidden="true"
        >
            <g fill="none" stroke="currentColor" strokeWidth="0.6">
                {paths.map((path, index) => (
                    <path key={index} d={path.d} opacity={path.opacity} />
                ))}
            </g>
        </svg>
    );
}
