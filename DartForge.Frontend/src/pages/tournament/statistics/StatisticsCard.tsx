import type { ReactNode } from "react";
import { formatPercent } from "../../../utils/formatStatistics";

export type CardTone = "default" | "blue" | "green" | "amber" | "purple" | "red";

interface StatisticsCardProps {
  label: string;
  value: string | number;
  hint?: string;
  icon?: ReactNode;
  tone?: CardTone;
}

const toneClasses: Record<CardTone, string> = {
  default: "border-gray-200 bg-white",
  blue: "border-blue-200 bg-blue-50/60",
  green: "border-green-200 bg-green-50/60",
  amber: "border-amber-200 bg-amber-50/60",
  purple: "border-purple-200 bg-purple-50/60",
  red: "border-red-200 bg-red-50/60",
};

const iconToneClasses: Record<CardTone, string> = {
  default: "bg-gray-100 text-gray-600",
  blue: "bg-blue-100 text-blue-700",
  green: "bg-green-100 text-green-700",
  amber: "bg-amber-100 text-amber-700",
  purple: "bg-purple-100 text-purple-700",
  red: "bg-red-100 text-red-700",
};

export function StatisticsCard({
  label,
  value,
  hint,
  icon,
  tone = "default",
}: StatisticsCardProps) {
  return (
    <div
      className={`rounded-xl border p-4 shadow-sm transition ${toneClasses[tone]}`}
    >
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <p className="text-xs font-medium uppercase tracking-wide text-gray-500">
            {label}
          </p>
          <p className="mt-1.5 text-2xl font-bold tracking-tight text-gray-900">
            {value}
          </p>
          {hint && <p className="mt-1 text-xs text-gray-500">{hint}</p>}
        </div>
        {icon && (
          <div
            className={`flex h-9 w-9 shrink-0 items-center justify-center rounded-lg ${iconToneClasses[tone]}`}
          >
            {icon}
          </div>
        )}
      </div>
    </div>
  );
}

interface ProgressCardProps {
  title: string;
  percentage: number;
  completed: number;
  total: number;
  unitLabel?: string;
  details?: string;
}

export function ProgressCard({
  title,
  percentage,
  completed,
  total,
  unitLabel = "Matches abgeschlossen",
  details,
}: ProgressCardProps) {
  const clamped = Math.max(0, Math.min(100, percentage));

  return (
    <div className="rounded-xl border border-gray-200 bg-white p-5 shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h3 className="text-sm font-semibold text-gray-900">{title}</h3>
          <p className="mt-0.5 text-xs text-gray-500">
            {completed} von {total} {unitLabel}
            {details ? ` · ${details}` : ""}
          </p>
        </div>
        <span className="rounded-full bg-blue-50 px-3 py-1 text-sm font-bold text-blue-700">
          {formatPercent(clamped)}
        </span>
      </div>
      <div className="mt-3 h-2.5 w-full overflow-hidden rounded-full bg-gray-100">
        <div
          className="h-full rounded-full bg-blue-600 transition-all duration-300"
          style={{ width: `${clamped}%` }}
        />
      </div>
    </div>
  );
}
