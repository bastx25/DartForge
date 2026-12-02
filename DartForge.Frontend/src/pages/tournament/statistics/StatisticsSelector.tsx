import { BarChart3, GitBranch, Layers } from "lucide-react";
import type {
  StatisticsBracketOptionDto,
  StatisticsGroupOptionDto,
} from "../../../dtos/statistics/TournamentStatisticsDto";
import { bracketStatusLabel } from "../../../enums/BracketStatus";

export type StatisticsViewMode = "overall" | "groups" | "brackets";

interface StatisticsSelectorProps {
  viewMode: StatisticsViewMode;
  onChangeViewMode: (mode: StatisticsViewMode) => void;
  groups: StatisticsGroupOptionDto[];
  selectedGroupId: number | null;
  onSelectGroup: (groupId: number) => void;
  brackets: StatisticsBracketOptionDto[];
  selectedBracketId: number | null;
  onSelectBracket: (bracketId: number) => void;
}

export function StatisticsSelector({
  viewMode,
  onChangeViewMode,
  groups,
  selectedGroupId,
  onSelectGroup,
  brackets,
  selectedBracketId,
  onSelectBracket,
}: StatisticsSelectorProps) {
  return (
    <div className="mb-6 space-y-4">
      <div className="flex flex-wrap gap-2 rounded-xl border border-gray-200 bg-white p-1.5 shadow-sm sm:inline-flex">
        <button
          type="button"
          onClick={() => onChangeViewMode("overall")}
          className={`inline-flex flex-1 items-center justify-center gap-2 rounded-lg px-4 py-2 text-sm font-semibold transition sm:flex-initial ${
            viewMode === "overall"
              ? "bg-blue-600 text-white shadow-sm"
              : "text-gray-600 hover:bg-gray-50 hover:text-gray-900"
          }`}
        >
          <BarChart3 className="h-4 w-4" aria-hidden="true" />
          Gesamt (Overall)
        </button>

        <button
          type="button"
          onClick={() => onChangeViewMode("groups")}
          className={`inline-flex flex-1 items-center justify-center gap-2 rounded-lg px-4 py-2 text-sm font-semibold transition sm:flex-initial ${
            viewMode === "groups"
              ? "bg-blue-600 text-white shadow-sm"
              : "text-gray-600 hover:bg-gray-50 hover:text-gray-900"
          }`}
        >
          <Layers className="h-4 w-4" aria-hidden="true" />
          Gruppen ({groups.length})
        </button>

        <button
          type="button"
          onClick={() => onChangeViewMode("brackets")}
          className={`inline-flex flex-1 items-center justify-center gap-2 rounded-lg px-4 py-2 text-sm font-semibold transition sm:flex-initial ${
            viewMode === "brackets"
              ? "bg-blue-600 text-white shadow-sm"
              : "text-gray-600 hover:bg-gray-50 hover:text-gray-900"
          }`}
        >
          <GitBranch className="h-4 w-4" aria-hidden="true" />
          Brackets ({brackets.length})
        </button>
      </div>

      {viewMode === "groups" && (
        <div className="rounded-xl border border-gray-200 bg-white p-4 shadow-sm">
          {groups.length === 0 ? (
            <p className="text-sm text-gray-500">
              Für dieses Turnier sind noch keine Gruppen vorhanden.
            </p>
          ) : (
            <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
              <span className="text-xs font-semibold uppercase tracking-wide text-gray-500">
                Gruppe auswählen
              </span>
              <div className="flex flex-wrap gap-2">
                {groups.map((group) => {
                  const active = group.id === selectedGroupId;
                  return (
                    <button
                      key={group.id}
                      type="button"
                      onClick={() => onSelectGroup(group.id)}
                      className={`inline-flex items-center gap-2 rounded-lg border px-3 py-1.5 text-xs font-semibold transition ${
                        active
                          ? "border-blue-600 bg-blue-600 text-white shadow-sm"
                          : "border-gray-300 bg-white text-gray-700 hover:bg-gray-50"
                      }`}
                    >
                      <span>{group.name}</span>
                      {group.isTiebreaker && (
                        <span
                          className={`rounded-full px-1.5 py-0.5 text-[10px] font-semibold ${
                            active
                              ? "bg-blue-500 text-white"
                              : "bg-purple-50 text-purple-700"
                          }`}
                        >
                          {group.sourceGroupName
                            ? `Tiebreaker (${group.sourceGroupName})`
                            : "Tiebreaker"}
                        </span>
                      )}
                    </button>
                  );
                })}
              </div>
            </div>
          )}
        </div>
      )}

      {viewMode === "brackets" && (
        <div className="rounded-xl border border-gray-200 bg-white p-4 shadow-sm">
          {brackets.length === 0 ? (
            <p className="text-sm text-gray-500">
              Für dieses Turnier sind noch keine Brackets generiert.
            </p>
          ) : (
            <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
              <span className="text-xs font-semibold uppercase tracking-wide text-gray-500">
                Bracket auswählen
              </span>
              <div className="flex flex-wrap gap-2">
                {brackets.map((bracket) => {
                  const active = bracket.id === selectedBracketId;
                  return (
                    <button
                      key={bracket.id}
                      type="button"
                      onClick={() => onSelectBracket(bracket.id)}
                      className={`inline-flex items-center gap-2 rounded-lg border px-3 py-1.5 text-xs font-semibold transition ${
                        active
                          ? "border-blue-600 bg-blue-600 text-white shadow-sm"
                          : "border-gray-300 bg-white text-gray-700 hover:bg-gray-50"
                      }`}
                    >
                      <span>{bracket.name}</span>
                      <span
                        className={`rounded-full px-1.5 py-0.5 text-[10px] font-medium ${
                          active
                            ? "bg-blue-500 text-white"
                            : "bg-gray-100 text-gray-600"
                        }`}
                      >
                        {bracketStatusLabel(bracket.status)}
                      </span>
                    </button>
                  );
                })}
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
