import React from 'react';

interface UsageMeterProps {
  label: string;
  used: number;
  limit: number;
  warningPercent?: number;
  format?: (value: number) => string;
}

const UsageMeter: React.FC<UsageMeterProps> = ({
  label,
  used,
  limit,
  warningPercent = 80,
  format = (value) => value.toLocaleString(),
}) => {
  const percent = limit > 0 ? Math.min(100, (used / limit) * 100) : 100;
  const color = percent >= 100 ? 'bg-red-600' : percent >= warningPercent ? 'bg-amber-500' : 'bg-blue-600';

  return (
    <div>
      <div className="flex items-baseline justify-between gap-2 text-xs">
        <span className="text-gray-600">{label}</span>
        <span className="font-medium text-gray-900">
          {format(used)} / {format(limit)}
        </span>
      </div>
      <div
        className="mt-1 h-2 overflow-hidden rounded-full bg-gray-200"
        role="progressbar"
        aria-label={label}
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={Math.round(percent)}
      >
        <div className={`h-full ${color}`} style={{ width: `${percent}%` }} />
      </div>
    </div>
  );
};

export default UsageMeter;
