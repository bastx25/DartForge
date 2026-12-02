import {
  AlertCircle,
  Award,
  CheckCircle2,
  Clock,
  Layers,
  Target,
  TrendingDown,
  Trophy,
  Users,
} from "lucide-react";
import type {
  PlayerStatisticsDto,
  TournamentStatisticsDto,
} from "../../../dtos/statistics/TournamentStatisticsDto";
import { PlayerStatisticsTable } from "./PlayerStatisticsTable";
import { ProgressCard, StatisticsCard } from "./StatisticsCard";
import {
  formatDecimal,
  formatPercent,
  formatSignedNumber,
} from "../../../utils/formatStatistics";

interface StatisticsOverviewProps {
  data: TournamentStatisticsDto;
}

function HighlightList({
  title,
  emptyText,
  players,
  metricLabel,
  renderMetric,
  tone,
  icon,
}: {
  title: string;
  emptyText: string;
  players: PlayerStatisticsDto[];
  metricLabel: string;
  renderMetric: (player: PlayerStatisticsDto) => string;
  tone: "green" | "red";
  icon: React.ReactNode;
}) {
  const badgeClasses =
    tone === "green"
      ? "bg-green-50 text-green-700"
      : "bg-red-50 text-red-700";

  return (
    <div className="rounded-xl border border-gray-200 bg-white p-5 shadow-sm">
      <div className="flex items-center gap-2.5">
        {icon}
        <h3 className="text-sm font-semibold text-gray-900">{title}</h3>
      </div>

      {players.length === 0 ? (
        <p className="mt-3 text-sm text-gray-500">{emptyText}</p>
      ) : (
        <ul className="mt-3 divide-y divide-gray-100">
          {players.map((player) => (
            <li
              key={player.tournamentPlayerId}
              className="flex items-center justify-between gap-3 py-2 first:pt-0 last:pb-0"
            >
              <div className="min-w-0">
                <p className="truncate text-sm font-semibold text-gray-900">
                  {player.playerName}
                </p>
                <p className="text-xs text-gray-500">
                  {player.matchesPlayed} Spiele · Siegquote{" "}
                  {formatPercent(player.winRate)} · Leg-Diff{" "}
                  {formatSignedNumber(player.legDifference)}
                </p>
              </div>
              <span
                className={`shrink-0 rounded-full px-2.5 py-1 text-xs font-semibold ${badgeClasses}`}
              >
                {renderMetric(player)} {metricLabel}
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

export function StatisticsOverview({ data }: StatisticsOverviewProps) {
  const { overview, mostWinsPlayers, mostLossesPlayers, players, results } =
    data;

  const playableMatches = Math.max(
    0,
    overview.totalMatches - overview.cancelledMatches,
  );

  const progressDetailsParts = [
    overview.groupMatchesTotal > 0
      ? `Gruppen ${overview.groupMatchesCompleted}/${overview.groupMatchesTotal}`
      : null,
    overview.bracketMatchesTotal > 0
      ? `Brackets ${overview.bracketMatchesCompleted}/${overview.bracketMatchesTotal}`
      : null,
    overview.byeMatches > 0 ? `${overview.byeMatches} Freilos(e)` : null,
  ].filter(Boolean);

  return (
    <div className="space-y-6">
      {/* Turnierübersicht KPI Cards */}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <StatisticsCard
          label="Spieler gesamt"
          value={overview.totalPlayers}
          hint={`${overview.qualifiedPlayers} für K.-o. qualifiziert`}
          icon={<Users className="h-4 w-4" aria-hidden="true" />}
          tone="blue"
        />

        <StatisticsCard
          label="Gruppen & Brackets"
          value={`${overview.totalGroups} / ${overview.totalBrackets}`}
          hint={
            overview.tiebreakerGroups > 0
              ? `inkl. ${overview.tiebreakerGroups} Tiebreaker-Gruppe(n)`
              : "Gruppen / K.-o.-Runden"
          }
          icon={<Layers className="h-4 w-4" aria-hidden="true" />}
        />

        <StatisticsCard
          label="Matches abgeschlossen"
          value={`${overview.completedMatches} / ${overview.totalMatches}`}
          hint={
            overview.byeMatches > 0
              ? `ohne ${overview.byeMatches} Freilos(e)`
              : `${overview.inProgressMatches} laufend · ${overview.cancelledMatches} abgesagt`
          }
          icon={<CheckCircle2 className="h-4 w-4" aria-hidden="true" />}
          tone="green"
        />

        <StatisticsCard
          label="Offene Matches"
          value={overview.openMatches}
          hint={`${overview.notStartedMatches} noch nicht gestartet · ${overview.matchesWithoutBoard} ohne Board`}
          icon={<Clock className="h-4 w-4" aria-hidden="true" />}
          tone={overview.openMatches > 0 ? "amber" : "default"}
        />
      </div>

      {/* Turnierfortschritt */}
      <ProgressCard
        title="Turnierfortschritt"
        percentage={overview.progressPercentage}
        completed={overview.completedMatches}
        total={playableMatches}
        unitLabel="regulären Matches abgeschlossen"
        details={
          progressDetailsParts.length > 0
            ? progressDetailsParts.join(" · ")
            : undefined
        }
      />

      {overview.totalMatches === 0 && overview.byeMatches === 0 && (
        <div className="flex items-start gap-3 rounded-xl border border-blue-200 bg-blue-50 p-4 text-sm text-blue-800">
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
          <p>
            Für dieses Turnier wurden noch keine Matches generiert. Erstelle auf
            der Verwaltungsseite Gruppen oder K.-o.-Runden, um detaillierte
            Match- und Ergebnisstatistiken zu sehen.
          </p>
        </div>
      )}

      {overview.totalMatches > 0 && overview.completedMatches === 0 && (
        <div className="flex items-start gap-3 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
          <Clock className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
          <p>
            Es wurden noch keine regulären Matches abgeschlossen. Sobald erste
            Ergebnisse eingetragen werden, erscheinen hier die Sieger-Highlights
            und Ergebnisverteilungen.
          </p>
        </div>
      )}

      {/* Spieler-Highlights */}
      <div className="grid gap-4 md:grid-cols-2">
        <HighlightList
          title="Meiste Siege"
          emptyText="Noch keine Siege aus abgeschlossenen Matches vorhanden."
          players={mostWinsPlayers}
          metricLabel="Siege"
          renderMetric={(p) => String(p.wins)}
          tone="green"
          icon={<Trophy className="h-4 w-4 text-green-600" aria-hidden="true" />}
        />

        <HighlightList
          title="Meiste Niederlagen"
          emptyText="Noch keine Niederlagen aus abgeschlossenen Matches vorhanden."
          players={mostLossesPlayers}
          metricLabel="Niederlagen"
          renderMetric={(p) => String(p.losses)}
          tone="red"
          icon={
            <TrendingDown className="h-4 w-4 text-red-600" aria-hidden="true" />
          }
        />
      </div>

      {/* Ergebnisstatistiken */}
      <section className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm">
        <div className="flex flex-col gap-1 border-b border-gray-200 px-6 py-5 sm:flex-row sm:items-center sm:justify-between sm:px-8">
          <div className="flex items-center gap-2">
            <Target className="h-4 w-4 text-blue-600" aria-hidden="true" />
            <h2 className="text-lg font-semibold text-gray-900">
              Ergebnisstatistiken
            </h2>
          </div>
          <span className="text-xs font-medium text-gray-500">
            {results.completedMatches} abgeschlossene Matches
          </span>
        </div>

        {results.completedMatches === 0 ? (
          <div className="px-6 py-8 text-center text-sm text-gray-500">
            Noch keine abgeschlossenen Matches vorhanden, um
            Ergebnisverteilungen auszuwerten.
          </div>
        ) : (
          <div className="space-y-6 p-6 sm:px-8">
            <dl className="grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
              <div className="rounded-lg border border-gray-100 bg-gray-50 p-3.5">
                <dt className="text-xs font-medium text-gray-500">
                  Siege / Niederlagen
                </dt>
                <dd className="mt-1 text-base font-bold text-gray-900">
                  {results.totalWins} : {results.totalLosses}
                  {results.winLossRatio != null && (
                    <span className="ml-1.5 text-xs font-medium text-gray-500">
                      ({formatDecimal(results.winLossRatio)})
                    </span>
                  )}
                </dd>
              </div>

              <div className="rounded-lg border border-gray-100 bg-gray-50 p-3.5">
                <dt className="text-xs font-medium text-gray-500">
                  Legs gesamt (Ø / Match)
                </dt>
                <dd className="mt-1 text-base font-bold text-gray-900">
                  {results.totalLegsPlayed}{" "}
                  <span className="text-xs font-medium text-gray-500">
                    (Ø {formatDecimal(results.averageLegsPerMatch)})
                  </span>
                </dd>
              </div>

              <div className="rounded-lg border border-gray-100 bg-gray-50 p-3.5">
                <dt className="text-xs font-medium text-gray-500">
                  Zu-Null-Siege / Knapp (±1)
                </dt>
                <dd className="mt-1 text-base font-bold text-gray-900">
                  {results.cleanSweeps} / {results.closeMatches}
                </dd>
              </div>

              <div className="rounded-lg border border-gray-100 bg-gray-50 p-3.5">
                <dt className="text-xs font-medium text-gray-500">
                  Höchster Score / Max. Legs
                </dt>
                <dd className="mt-1 text-base font-bold text-gray-900">
                  {results.highestWinningScore ?? "—"} /{" "}
                  {results.highestTotalLegsInMatch ?? "—"}
                </dd>
              </div>

              <div className="rounded-lg border border-gray-100 bg-gray-50 p-3.5">
                <dt className="text-xs font-medium text-gray-500">
                  Ø Spieldauer (erfasst)
                </dt>
                <dd className="mt-1 text-base font-bold text-gray-900">
                  {results.averageMatchDurationMinutes != null
                    ? `${formatDecimal(results.averageMatchDurationMinutes, 1)} min`
                    : "—"}
                </dd>
              </div>
            </dl>

            {results.scoreDistributions.length > 0 && (
              <div>
                <div className="mb-3 flex items-center gap-2">
                  <Award
                    className="h-4 w-4 text-gray-500"
                    aria-hidden="true"
                  />
                  <h3 className="text-sm font-semibold text-gray-900">
                    Ergebnisverteilung (Sieger : Verlierer)
                  </h3>
                </div>
                <div className="space-y-2.5">
                  {results.scoreDistributions.map((dist) => (
                    <div
                      key={dist.scoreLabel}
                      className="grid grid-cols-[72px_minmax(0,1fr)_96px] items-center gap-3 text-sm"
                    >
                      <span className="font-mono font-semibold text-gray-900">
                        {dist.scoreLabel}
                      </span>
                      <div className="h-3 overflow-hidden rounded-full bg-gray-100">
                        <div
                          className="h-full rounded-full bg-blue-600"
                          style={{
                            width: `${Math.max(4, Math.min(100, dist.percentage))}%`,
                          }}
                        />
                      </div>
                      <span className="text-right text-xs font-medium text-gray-600">
                        {dist.count}× ({formatPercent(dist.percentage)})
                      </span>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>
        )}
      </section>

      {/* Spielertabelle Gesamt */}
      <PlayerStatisticsTable
        players={players}
        title="Spielerstatistiken (Gesamt)"
        subtitle="Alle Turnierteilnehmer über Gruppen- und K.-o.-Phase hinweg (ohne Freilose als gespielte Matches)."
        emptyMessage="Diesem Turnier sind noch keine Spieler zugeordnet."
        showGroupColumn={true}
        showQualifiedBadge={true}
        showByesColumn={true}
      />
    </div>
  );
}
