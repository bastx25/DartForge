import { useEffect, useState } from "react";
import type { GroupDto } from "../../dtos/group/GroupDto";
import type { GroupStandingsDto } from "../../dtos/group/GroupStandingsDto";
import type { MatchDto } from "../../dtos/match/MatchDto";
import {
  getMatchesByGroupId,
  getStandingsByGroupId,
} from "../../services/groupService";
import {
  getPublicGroupMatches,
  getPublicGroupStandings,
} from "../../services/publicTournamentService";
import { formatSignedNumber } from "../../utils/formatStatistics";
import { DashboardMatch } from "./DashboardMatch";

interface DashboardGroupProps {
  group: GroupDto;
  tournamentCode?: string;
}

export function DashboardGroup({ group, tournamentCode }: DashboardGroupProps) {
  const [matches, setMatches] = useState<MatchDto[]>([]);
  const [standings, setStandings] = useState<GroupStandingsDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let isCancelled = false;

    const loadGroupData = async () => {
      try {
        setLoading(true);
        setError(null);

        const [matchResponse, standingsResponse] = await Promise.all([
          tournamentCode
            ? getPublicGroupMatches(tournamentCode, group.id)
            : getMatchesByGroupId(group.id),
          (tournamentCode
            ? getPublicGroupStandings(tournamentCode, group.id)
            : getStandingsByGroupId(group.id)
          ).catch(() => null),
        ]);

        if (!isCancelled) {
          setMatches(matchResponse);
          setStandings(standingsResponse);
        }
      } catch (err) {
        if (!isCancelled) {
          console.error("Fehler beim Laden der Gruppen-Matches:", err);
          setError("Die Matches dieser Gruppe konnten nicht geladen werden.");
        }
      } finally {
        if (!isCancelled) {
          setLoading(false);
        }
      }
    };

    void loadGroupData();

    return () => {
      isCancelled = true;
    };
  }, [group.id, tournamentCode]);

  const isTiebreaker =
    group.isTiebreaker ||
    standings?.isTiebreaker ||
    group.name.toLowerCase().includes("tiebreaker");

  const sourceGroupName = group.sourceGroupName ?? standings?.sourceGroupName;
  const tiebreakerStatus = standings?.tiebreakerStatusLabel;
  const groupRows = standings?.standings ?? [];
  const isGroupSettled =
    !isTiebreaker &&
    standings !== null &&
    !standings.hasOpenRegularMatches &&
    !standings.tiebreakerRequired &&
    standings.totalMatches > 0;

  return (
    <section
      className={`overflow-hidden rounded-xl border bg-white shadow-sm ${
        isTiebreaker ? "border-purple-200" : "border-gray-200"
      }`}
    >
      <div
        className={`border-b px-6 py-5 sm:px-8 ${
          isTiebreaker
            ? "border-purple-100 bg-purple-50/40"
            : "border-gray-200"
        }`}
      >
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="text-lg font-semibold text-gray-900">
                {group.name}
              </h2>

              {isTiebreaker && (
                <span className="rounded-full bg-purple-100 px-2.5 py-0.5 text-xs font-semibold text-purple-800">
                  Tiebreaker
                </span>
              )}

              {isTiebreaker && sourceGroupName && (
                <span className="rounded-full bg-white px-2.5 py-0.5 text-xs font-medium text-purple-700 ring-1 ring-purple-200">
                  Entscheidung für {sourceGroupName}
                </span>
              )}

              {!isTiebreaker && tiebreakerStatus && (
                <span
                  className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${
                    standings?.hasPendingTiebreaker
                      ? "bg-purple-100 text-purple-800"
                      : standings?.tiebreakerRequired
                        ? "bg-amber-100 text-amber-800"
                        : "bg-green-50 text-green-700"
                  }`}
                >
                  {tiebreakerStatus}
                </span>
              )}
            </div>

            {!isTiebreaker && (
              <p className="mt-1 text-xs text-gray-500">
                Weiterkommer: {standings?.qualifiersPerGroup ?? group.qualifiersPerGroup}
                {standings
                  ? ` · ${standings.completedMatches} / ${standings.totalMatches} Matches abgeschlossen`
                  : ""}
              </p>
            )}
          </div>

          <span className="text-sm font-medium text-gray-500">
            {matches.length} {matches.length === 1 ? "Match" : "Matches"}
          </span>
        </div>
      </div>

      {loading && (
        <div className="px-6 py-6 text-sm text-gray-400">
          Gruppendaten werden geladen...
        </div>
      )}

      {error && (
        <div className="px-6 py-4 text-sm text-red-600">{error}</div>
      )}

      {/* Tabellenstand ausschließlich für reguläre Gruppen (Tiebreaker-Gruppen sind Entscheidungsmatches ohne Gruppenphase) */}
      {!loading && !error && !isTiebreaker && groupRows.length > 0 && (
        <div className="border-b border-gray-200 bg-gray-50/40 overflow-x-auto">
          <table className="min-w-full divide-y divide-gray-200 text-left text-xs sm:text-sm">
            <thead className="bg-gray-50 text-[11px] font-semibold uppercase tracking-wide text-gray-500">
              <tr>
                <th className="px-4 py-2.5 sm:pl-8">Platz</th>
                <th className="px-4 py-2.5">Spieler</th>
                <th className="px-3 py-2.5 text-right">Sp.</th>
                <th className="px-3 py-2.5 text-right">Siege</th>
                <th className="px-3 py-2.5 text-right">Nied.</th>
                <th className="px-3 py-2.5 text-right">Legs</th>
                <th className="px-3 py-2.5 text-right">Diff</th>
                <th className="px-4 py-2.5 text-right sm:pr-8">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 bg-white">
              {groupRows.map((row) => (
                <tr key={row.tournamentPlayerId}>
                  <td className="whitespace-nowrap px-4 py-2.5 font-bold text-gray-900 sm:pl-8">
                    {row.rank}.
                  </td>
                  <td className="px-4 py-2.5 font-medium text-gray-900">
                    <span>{row.playerName}</span>
                    {row.resolvedViaTiebreaker && (
                      <span className="ml-2 rounded-full bg-purple-50 px-2 py-0.5 text-[10px] font-semibold text-purple-700">
                        Tiebreaker gewonnen
                      </span>
                    )}
                  </td>
                  <td className="whitespace-nowrap px-3 py-2.5 text-right text-gray-700">
                    {row.matchesPlayed}
                  </td>
                  <td className="whitespace-nowrap px-3 py-2.5 text-right font-semibold text-green-700">
                    {row.wins}
                  </td>
                  <td className="whitespace-nowrap px-3 py-2.5 text-right text-gray-600">
                    {row.losses}
                  </td>
                  <td className="whitespace-nowrap px-3 py-2.5 text-right text-gray-700">
                    {row.legsWon} : {row.legsLost}
                  </td>
                  <td
                    className={`whitespace-nowrap px-3 py-2.5 text-right font-semibold ${
                      row.legDifference > 0
                        ? "text-green-700"
                        : row.legDifference < 0
                          ? "text-red-600"
                          : "text-gray-500"
                    }`}
                  >
                    {formatSignedNumber(row.legDifference)}
                  </td>
                  <td className="whitespace-nowrap px-4 py-2.5 text-right sm:pr-8">
                    {row.isQualifiedForKnockout ? (
                      <span className="rounded-full bg-green-50 px-2.5 py-0.5 text-xs font-semibold text-green-700">
                        Qualifiziert
                      </span>
                    ) : row.isTiedAtCutoff ? (
                      <span className="rounded-full bg-amber-50 px-2.5 py-0.5 text-xs font-semibold text-amber-700">
                        Tiebreaker
                      </span>
                    ) : isGroupSettled ? (
                      <span className="text-xs text-gray-400">
                        Nicht qualifiziert
                      </span>
                    ) : (
                      <span className="text-xs text-gray-400">—</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {!loading && !error && matches.length === 0 && (
        <div className="px-6 py-6 text-sm text-gray-400">
          Noch keine Matches in dieser Gruppe vorhanden.
        </div>
      )}

      {!loading && !error && matches.length > 0 && (
        <div className="divide-y divide-gray-100">
          {matches.map((match, index) => (
            <DashboardMatch
              key={match.id}
              match={match}
              index={index}
              isTiebreakerMatch={isTiebreaker}
            />
          ))}
        </div>
      )}
    </section>
  );
}
