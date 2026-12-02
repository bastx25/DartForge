import { Award, CheckCircle2, Clock, Layers, Trophy, Users } from "lucide-react";
import type { GroupStatisticsDto } from "../../../dtos/statistics/TournamentStatisticsDto";
import { ProgressCard, StatisticsCard } from "./StatisticsCard";
import {
  formatDecimal,
  formatPercent,
  formatSignedNumber,
} from "../../../utils/formatStatistics";

interface GroupStatisticsProps {
  data: GroupStatisticsDto;
}

export function GroupStatistics({ data }: GroupStatisticsProps) {
  const playableMatches = Math.max(0, data.totalMatches - data.cancelledMatches);

  return (
    <div className="space-y-6">
      {/* Gruppen-Header */}
      <section className="rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="text-xl font-bold text-gray-900">
                {data.groupName}
              </h2>
              {data.isTiebreaker ? (
                <>
                  <span className="rounded-full bg-purple-100 px-2.5 py-0.5 text-xs font-semibold text-purple-800">
                    Tiebreaker-Match
                  </span>
                  {data.sourceGroupName && (
                    <span className="rounded-full bg-purple-50 px-2.5 py-0.5 text-xs font-medium text-purple-700">
                      Für {data.sourceGroupName}
                    </span>
                  )}
                </>
              ) : (
                <>
                  <span className="rounded-full bg-blue-50 px-2.5 py-0.5 text-xs font-semibold text-blue-700">
                    Qualifikationsplätze: {data.qualifiersPerGroup}
                  </span>
                  {data.tiebreakerStatusLabel && (
                    <span
                      className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${
                        data.hasPendingTiebreaker
                          ? "bg-purple-100 text-purple-800"
                          : data.tiebreakerRequired
                            ? "bg-amber-100 text-amber-800"
                            : "bg-green-50 text-green-700"
                      }`}
                    >
                      {data.tiebreakerStatusLabel}
                    </span>
                  )}
                </>
              )}
            </div>
            <p className="mt-1 text-sm text-gray-500">
              {data.playerCount} Teilnehmer · {data.totalMatches} Matches ·{" "}
              {data.totalLegsPlayed} gespielte Legs
              {data.completedMatches > 0
                ? ` (Ø ${formatDecimal(data.averageLegsPerMatch)} pro Match)`
                : ""}
            </p>
          </div>
        </div>
      </section>

      {/* KPI Cards */}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <StatisticsCard
          label="Teilnehmer"
          value={data.playerCount}
          hint={`${data.qualifiedPlayers.length} für K.-o. markiert`}
          icon={<Users className="h-4 w-4" aria-hidden="true" />}
          tone="blue"
        />

        <StatisticsCard
          label="Matches gesamt"
          value={data.totalMatches}
          hint={
            data.byeMatches > 0
              ? `zzgl. ${data.byeMatches} Freilos(e)`
              : `${data.matchesWithoutBoard} ohne Board`
          }
          icon={<Layers className="h-4 w-4" aria-hidden="true" />}
        />

        <StatisticsCard
          label="Abgeschlossen"
          value={data.completedMatches}
          hint={`${formatPercent(data.progressPercentage)} erledigt`}
          icon={<CheckCircle2 className="h-4 w-4" aria-hidden="true" />}
          tone="green"
        />

        <StatisticsCard
          label="Offene Matches"
          value={data.openMatches}
          hint={`${data.notStartedMatches} noch nicht gestartet · ${data.inProgressMatches} laufend`}
          icon={<Clock className="h-4 w-4" aria-hidden="true" />}
          tone={data.openMatches > 0 ? "amber" : "default"}
        />
      </div>

      {/* Gruppenfortschritt */}
      <ProgressCard
        title={`Fortschritt ${data.groupName}`}
        percentage={data.progressPercentage}
        completed={data.completedMatches}
        total={playableMatches}
        unitLabel="Gruppen-Matches abgeschlossen"
      />

      {/* Beste Spieler & Qualifizierte Spieler */}
      <div className="grid gap-4 md:grid-cols-2">
        <div className="rounded-xl border border-gray-200 bg-white p-5 shadow-sm">
          <div className="flex items-center gap-2">
            <Trophy className="h-4 w-4 text-amber-600" aria-hidden="true" />
            <h3 className="text-sm font-semibold text-gray-900">
              Beste Spieler der Gruppe
            </h3>
          </div>
          {data.topPlayers.length === 0 ? (
            <p className="mt-3 text-sm text-gray-500">
              Noch keine abgeschlossenen Matches in dieser Gruppe vorhanden.
            </p>
          ) : (
            <ul className="mt-3 divide-y divide-gray-100">
              {data.topPlayers.map((player) => (
                <li
                  key={player.tournamentPlayerId}
                  className="flex items-center justify-between gap-3 py-2 first:pt-0 last:pb-0"
                >
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-gray-900">
                      {player.playerName}
                    </p>
                    <p className="text-xs text-gray-500">
                      {player.wins} Siege · Legs {player.legsWon}:
                      {player.legsLost} ({formatSignedNumber(player.legDifference)}
                      )
                    </p>
                  </div>
                  <span className="shrink-0 rounded-full bg-amber-50 px-2.5 py-1 text-xs font-semibold text-amber-700">
                    Platz {player.rank}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </div>

        <div className="rounded-xl border border-gray-200 bg-white p-5 shadow-sm">
          <div className="flex items-center gap-2">
            <Award className="h-4 w-4 text-green-600" aria-hidden="true" />
            <h3 className="text-sm font-semibold text-gray-900">
              Qualifizierte Spieler für K.-o.-Phase
            </h3>
          </div>
          {data.qualifiedPlayers.length === 0 ? (
            <p className="mt-3 text-sm text-gray-500">
              Aktuell sind noch keine Spieler dieser Gruppe für die K.-o.-Phase
              qualifiziert markiert.
            </p>
          ) : (
            <ul className="mt-3 divide-y divide-gray-100">
              {data.qualifiedPlayers.map((player) => (
                <li
                  key={player.tournamentPlayerId}
                  className="flex items-center justify-between gap-3 py-2 first:pt-0 last:pb-0"
                >
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-gray-900">
                      {player.playerName}
                    </p>
                    <p className="text-xs text-gray-500">
                      Tabellenplatz {player.rank} · Siegquote{" "}
                      {formatPercent(player.winRate)}
                    </p>
                  </div>
                  <span className="shrink-0 rounded-full bg-green-50 px-2.5 py-1 text-xs font-semibold text-green-700">
                    Qualifiziert
                  </span>
                </li>
              ))}
            </ul>
          )}
        </div>
      </div>

      {/* Tabellenstand / Tiebreaker-Ergebnis */}
      <section className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm">
        <div className="border-b border-gray-200 px-6 py-5 sm:px-8">
          <h3 className="text-lg font-semibold text-gray-900">
            {data.isTiebreaker
              ? `Tiebreaker-Ergebnis · ${data.groupName}`
              : `Tabellenstand · ${data.groupName}`}
          </h3>
          <p className="mt-0.5 text-sm text-gray-500">
            {data.isTiebreaker
              ? `Entscheidungsspiele für ${data.sourceGroupName ?? "die ursprüngliche Gruppe"} (keine reguläre Gruppenphase).`
              : "Sortierung nach Gruppenwertung: Siege, Leg-Differenz und gewonnene Legs."}
          </p>
        </div>

        {data.standings.length === 0 ? (
          <div className="px-6 py-10 text-center text-sm text-gray-500">
            Dieser Gruppe sind noch keine Spieler zugeordnet.
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-gray-200 text-left text-sm">
              <thead className="bg-gray-50 text-xs font-semibold uppercase tracking-wide text-gray-500">
                <tr>
                  <th className="px-4 py-3 sm:pl-8">Platz</th>
                  <th className="px-4 py-3">Spieler</th>
                  <th className="px-4 py-3 text-right">Spiele</th>
                  <th className="px-4 py-3 text-right">Siege</th>
                  <th className="px-4 py-3 text-right">Niederl.</th>
                  <th className="px-4 py-3 text-right">Siegquote</th>
                  <th className="px-4 py-3 text-right">Legs</th>
                  <th className="px-4 py-3 text-right">Diff</th>
                  <th className="px-4 py-3 text-right sm:pr-8">K.-o.-Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100 bg-white">
                {data.standings.map((row) => (
                  <tr key={row.tournamentPlayerId} className="hover:bg-gray-50">
                    <td className="whitespace-nowrap px-4 py-3 font-bold text-gray-900 sm:pl-8">
                      {row.rank}.
                    </td>
                    <td className="px-4 py-3 font-medium text-gray-900">
                      <span>{row.playerName}</span>
                      {row.resolvedViaTiebreaker && (
                        <span className="ml-2 rounded-full bg-purple-50 px-2 py-0.5 text-[10px] font-semibold text-purple-700">
                          Tiebreaker gewonnen
                        </span>
                      )}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-right text-gray-900">
                      {row.matchesPlayed}
                      {row.openMatches > 0 && (
                        <span className="ml-1 text-xs text-gray-400">
                          (+{row.openMatches})
                        </span>
                      )}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-right font-semibold text-green-700">
                      {row.wins}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-right text-gray-600">
                      {row.losses}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-right font-semibold text-gray-900">
                      {row.matchesPlayed > 0
                        ? formatPercent(row.winRate)
                        : "—"}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-right text-gray-700">
                      {row.legsWon} : {row.legsLost}
                    </td>
                    <td
                      className={`whitespace-nowrap px-4 py-3 text-right font-semibold ${
                        row.legDifference > 0
                          ? "text-green-700"
                          : row.legDifference < 0
                            ? "text-red-600"
                            : "text-gray-500"
                      }`}
                    >
                      {formatSignedNumber(row.legDifference)}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-right sm:pr-8">
                      {row.isQualifiedForKnockout ? (
                        <span className="rounded-full bg-green-50 px-2.5 py-0.5 text-xs font-semibold text-green-700">
                          Qualifiziert
                        </span>
                      ) : row.isTiedAtCutoff ? (
                        <span className="rounded-full bg-amber-50 px-2.5 py-0.5 text-xs font-semibold text-amber-700">
                          Tiebreaker
                        </span>
                      ) : !data.hasOpenRegularMatches &&
                        !data.tiebreakerRequired &&
                        data.totalMatches > 0 ? (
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
      </section>
    </div>
  );
}
