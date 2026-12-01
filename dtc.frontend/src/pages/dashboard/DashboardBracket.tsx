import { useEffect, useState } from "react";

import { bracketStatusLabel } from "../../enums/BracketStatus";
import { formatDate } from "../../utils/formatDate";
import { DashboardMatch } from "./DashboardMatch";
import type { MatchDto } from "../../dtos/match/MatchDto";
import type { BracketDto } from "../../dtos/brackets/BracketDto";
import { getMatchesByBracketId } from "../../services/bracketService";
import { getPublicBracketMatches } from "../../services/publicTournamentService";

interface DashboardBracketProps {
  bracket: BracketDto;
  tournamentCode?: string;
}

export function DashboardBracket({
  bracket,
  tournamentCode,
}: DashboardBracketProps) {
  const [matches, setMatches] = useState<MatchDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let isCancelled = false;

    const loadMatches = async () => {
      try {
        setLoading(true);
        setError(null);
        const response = tournamentCode
          ? await getPublicBracketMatches(tournamentCode, bracket.id)
          : await getMatchesByBracketId(bracket.id);
        if (!isCancelled) {
          setMatches(response);
        }
      } catch (err) {
        if (!isCancelled) {
          console.error("Fehler beim Laden der Runden-Matches:", err);
          setError("Die Matches dieser Runde konnten nicht geladen werden.");
        }
      } finally {
        if (!isCancelled) {
          setLoading(false);
        }
      }
    };

    void loadMatches();

    return () => {
      isCancelled = true;
    };
  }, [bracket.id, tournamentCode]);

  return (
    <section className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm">
      <div className="border-b border-gray-200 px-6 py-5 sm:px-8">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="text-lg font-semibold text-gray-900">
                {bracket.name ?? `Runde ${bracket.sequence}`}
              </h2>
              <span className="rounded-full bg-gray-100 px-2.5 py-1 text-xs font-medium text-gray-600">
                {bracketStatusLabel(bracket.status)}
              </span>
            </div>
            <p className="mt-1 text-sm text-gray-500">
              Geplanter Start: {formatDate(bracket.plannedStart)}
            </p>
          </div>
          <span className="text-sm font-medium text-gray-500">
            {matches.length} {matches.length === 1 ? "Match" : "Matches"}
          </span>
        </div>
      </div>

      {loading && (
        <div className="px-6 py-6 text-sm text-gray-400">
          Matches werden geladen...
        </div>
      )}

      {error && (
        <div className="px-6 py-4 text-sm text-red-600">{error}</div>
      )}

      {!loading && !error && matches.length === 0 && (
        <div className="px-6 py-6 text-sm text-gray-400">
          Noch keine Matches in dieser Runde vorhanden.
        </div>
      )}

      {!loading && !error && matches.length > 0 && (
        <div className="divide-y divide-gray-100">
          {matches.map((match, index) => (
            <DashboardMatch key={match.id} match={match} index={index} />
          ))}
        </div>
      )}
    </section>
  );
}
