import React from 'react';
import TrendLine from './TrendLine';

export interface Bar {
  label: string;
  value: number;
}

const format = (value: number) => value.toLocaleString(undefined, { maximumFractionDigits: 2 });

/** Up to this many parts each gets its own row; more are drawn as a trend line. */
const MAX_ROWS = 14;

/** A small chart that fits the chat box on any screen. Losses are red. */
const BarList: React.FC<{ bars: Bar[] }> = ({ bars }) => {
  const largest = Math.max(...bars.map((bar) => Math.abs(bar.value)), 0);
  const size = (value: number) => (largest ? (Math.abs(value) / largest) * 100 : 0);
  const colour = (value: number) => (value < 0 ? 'bg-red-500' : 'bg-blue-500');

  if (bars.length === 0) return <p className="text-gray-500">Nothing to show.</p>;

  if (bars.length <= MAX_ROWS) {
    return (
      <ul className="space-y-1.5">
        {bars.map((bar) => (
          <li key={bar.label}>
            <div className="flex justify-between gap-3 text-xs">
              <span className="min-w-0 break-words text-gray-600">{bar.label}</span>
              <span className={`shrink-0 ${bar.value < 0 ? 'text-red-600' : 'text-gray-900'}`}>{format(bar.value)}</span>
            </div>
            <div className="h-1.5 rounded-full bg-gray-100">
              <div className={`h-1.5 rounded-full ${colour(bar.value)}`} style={{ width: `${size(bar.value)}%` }} />
            </div>
          </li>
        ))}
      </ul>
    );
  }

  return <TrendLine bars={bars} />;
};

export default BarList;
