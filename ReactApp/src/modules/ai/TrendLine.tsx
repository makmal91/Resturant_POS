import React, { useState } from 'react';
import type { Bar } from './BarList';

const format = (value: number) => value.toLocaleString(undefined, { maximumFractionDigits: 2 });
const WIDTH = 300;
const HEIGHT = 110;
const PAD = 6;

/** A single trend with a zero line. Point, or touch, anywhere to read one value. */
const TrendLine: React.FC<{ bars: Bar[] }> = ({ bars }) => {
  const [active, setActive] = useState<number | null>(null);
  const top = Math.max(0, ...bars.map((bar) => bar.value));
  const bottom = Math.min(0, ...bars.map((bar) => bar.value));
  const span = top - bottom || 1;
  const x = (index: number) => PAD + (index * (WIDTH - PAD * 2)) / Math.max(1, bars.length - 1);
  const y = (value: number) => PAD + ((top - value) * (HEIGHT - PAD * 2)) / span;
  const line = bars.map((bar, index) => `${x(index)},${y(bar.value)}`).join(' ');
  const highest = bars.reduce((a, b) => (b.value > a.value ? b : a));
  const lowest = bars.reduce((a, b) => (b.value < a.value ? b : a));
  const point = active === null ? null : bars[active];

  const pick = (event: React.PointerEvent<SVGSVGElement>) => {
    const box = event.currentTarget.getBoundingClientRect();
    const position = ((event.clientX - box.left) / box.width) * WIDTH;
    const index = Math.round(((position - PAD) / (WIDTH - PAD * 2)) * (bars.length - 1));
    setActive(Math.min(bars.length - 1, Math.max(0, index)));
  };

  return (
    <div className="w-full min-w-[min(16rem,66vw)]">
      <svg
        viewBox={`0 0 ${WIDTH} ${HEIGHT}`}
        className="block w-full touch-pan-y"
        role="img"
        aria-label={`Highest ${highest.label} ${format(highest.value)}, lowest ${lowest.label} ${format(lowest.value)}`}
        onPointerMove={pick}
        onPointerDown={pick}
        onPointerLeave={(event) => event.pointerType === 'mouse' && setActive(null)}
      >
        <line x1={PAD} x2={WIDTH - PAD} y1={y(0)} y2={y(0)} stroke="#d1d5db" />
        <polygon points={`${x(0)},${y(0)} ${line} ${x(bars.length - 1)},${y(0)}`} fill="#3b82f6" opacity="0.1" />
        <polyline points={line} fill="none" stroke="#2563eb" strokeWidth="2" strokeLinejoin="round" />
        {active !== null && (
          <>
            <line x1={x(active)} x2={x(active)} y1={PAD} y2={HEIGHT - PAD} stroke="#9ca3af" />
            <circle cx={x(active)} cy={y(bars[active].value)} r="4" fill="#2563eb" stroke="#fff" strokeWidth="2" />
          </>
        )}
      </svg>
      <div className="flex justify-between text-[11px] text-gray-500">
        <span>{bars[0].label}</span>
        <span>{bars[bars.length - 1].label}</span>
      </div>
      <p className="mt-1 text-xs text-gray-600">
        {point ? (
          <>
            {point.label}: <span className={point.value < 0 ? 'text-red-600' : 'font-medium text-gray-900'}>{format(point.value)}</span>
          </>
        ) : (
          <>
            Highest: {highest.label} ({format(highest.value)})<br />
            Lowest: {lowest.label} ({format(lowest.value)})
          </>
        )}
      </p>
    </div>
  );
};

export default TrendLine;
