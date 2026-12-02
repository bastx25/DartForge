import {
  AlertCircle,
  ArrowRightCircle,
  CheckCircle2,
  Clock,
  GitBranch,
  Trophy,
  Users,
} from "lucide-react";
import type { BracketStatisticsDto } from "../../../dtos/statistics/TournamentStatisticsDto";
import { bracketStatusLabel } from "../../../enums/BracketStatus";
import { formatDate } from "../../../utils/formatDate";
import { PlayerStatisticsTable } from "./PlayerStatisticsTable";
import { ProgressCard, StatisticsCard } from "./StatisticsCard";
import {
  formatPercent,
  formatSignedNumber,
} from "../../../utils/formatStatistics";

interface BracketStatisticsProps {
  data: BracketStatisticsDto;
}

export function BracketStatistics({ data }: BracketStatisticsProps) {
  const playableMatches = Math.max(0, data.totalMatches - data.cancelledMatches);

  return (
    <div className="space-y-6">
      {/* Bracket Header */}
      <section className="rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <div className="flex flex-wrap items-center gap-2.5">
              <h2 className="text-xl font-bold text-gray-900">
                {data.bracketName}
              </h2>
              <span className="rounded-full bg-gray-100 px-2.5 py-0.5 text-xs font-semibold text-gray-700">
                {bracketStatusLabel(data.status)}
              </span>
              {data.byeMatches > 0 && (
                <span className="rounded-full bg-purple-50 px-2.5 py-0.5 text-xs font-semibold text-purple-700">
                  {data.byeMatches} Freilos(e)
                </span>
              )}
            </div>
            <p className="mt-1 text-sm text-gray-500">
              Geplanter Start: {formatDate(data.plannedStart)}
              {data.plannedEnd
                ? ` · Geplantes Ende: ${formatDate(data.plannedEnd)}`
                : ""}
            </p>
          </div>
          <div className="text-sm font-medium text-gray-600">
            Entschieden:{" "}
            <span className="font-bold text-gray-900">
              {data.decidedEncounters}
            </span>{" "}
            / {data.totalEncounters} Begegnungen
          </div>
        </div>
      </section>

      {/* Sieger / Vorrücken Banner */}
      {data.isFinalBracket ? (
        data.winner ? (
          <div className="flex flex-col gap-3 rounded-xl border border-green-200 bg-green-50 p-5 shadow-sm sm:flex-row sm:items-center sm:justify-between">
            <div className="flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-green-100 text-green-700">
                <Trophy className="h-5 w-5" aria-hidden="true" />
              </div>
              <div>
                <p className="text-xs font-semibold uppercase tracking-wide text-green-700">
                  Sieger des Brackets
                </p>
                <p className="text-lg font-bold text-green-950">
                  {data.winner.playerName}
                </p>
              </div>
            </div>
            <div className="text-sm font-medium text-green-800">
              Legs {data.winner.legsWon} : {data.winner.legsLost} (
              {formatSignedNumber(data.winner.legDifference)})
            </div>
          </div>
        ) : (
          <div className="flex items-start gap-3 rounded-xl border border-blue-200 bg-blue-50 p-4 text-sm text-blue-800">
            <Clock className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
            <p>
              Der Sieger dieses Final-Brackets steht noch nicht fest. Es stehen
              noch {data.pendingEncounters} Begegnung(en) aus.
            </p>
          </div>
        )
      ) : (
        data.hasNextBracket && (
          <div className="flex flex-col gap-2 rounded-xl border border-blue-200 bg-blue-50 p-4 text-sm text-blue-900 sm:flex-row sm:items-center sm:justify-between">
            <div className="flex items-center gap-2.5">
              <ArrowRightCircle
                className="h-4 w-4 shrink-0 text-blue-700"
                aria-hidden="true"
              />
              <span>
                Automatisches Vorrücken in{" "}
                <strong>{data.nextBracketName}</strong>:{" "}
                {data.advancingWinnersCount} Sieger aus diesem Bracket ermittelt
                (inkl. Freilose).
              </span>
            </div>
            <span className="shrink-0 rounded-full bg-white px-3 py-1 text-xs font-semibold text-blue-700 shadow-xs">
              {data.advancedToNextBracketCount} / {data.advancingWinnersCount}{" "}
              bereits vorgerückt
            </span>
          </div>
        )
      )}

      {/* KPI Cards */}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <StatisticsCard
          label="Teilnehmer"
          value={data.participantCount}
          hint={
            data.openParticipantSlots > 0
              ? `${data.openParticipantSlots} Startplatz/-plätze noch TBD`
              : "Alle Startplätze besetzt"
          }
          icon={<Users className="h-4 w-4" aria-hidden="true" />}
          tone="blue"
        />

        <StatisticsCard
          label="Reguläre Matches"
          value={data.totalMatches}
          hint={
            data.byeMatches > 0
              ? `ohne ${data.byeMatches} Freilos(e)`
              : `${data.totalEncounters} Begegnungen gesamt`
          }
          icon={<GitBranch className="h-4 w-4" aria-hidden="true" />}
        />

        <StatisticsCard
          label="Abgeschlossen"
          value={data.completedMatches}
          hint={`${data.decidedEncounters} entschiedene Begegnungen (inkl. Freilose)`}
          icon={<CheckCircle2 className="h-4 w-4" aria-hidden="true" />}
          tone="green"
        />

        <StatisticsCard
          label="Offene Matches"
          value={data.openMatches}
          hint={`${data.notStartedMatches} noch nicht gestartet · ${data.matchesWithoutBoard} ohne Board`}
          icon={<Clock className="h-4 w-4" aria-hidden="true" />}
          tone={data.openMatches > 0 ? "amber" : "default"}
        />
      </div>

      {/* Fortschritt + Detail-Aufschlüsselung */}
      <div className="space-y-4">
        <ProgressCard
          title={`Fortschritt ${data.bracketName}`}
          percentage={data.progressPercentage}
          completed={data.completedMatches}
          total={playableMatches}
          unitLabel="regulären Matches abgeschlossen"
          details={
            data.byeMatches > 0
              ? `${data.byeMatches} Freilos(e) separat gezählt`
              : undefined
          }
        />

        <div className="grid gap-3 rounded-xl border border-gray-200 bg-white p-5 shadow-sm sm:grid-cols-2 lg:grid-cols-5">
          <div>
            <p className="text-xs font-medium text-gray-500">Bereit (2 Spieler)</p>
            <p className="mt-1 text-base font-bold text-gray-900">
              {data.readyToPlayMatches}
            </p>
          </div>
          <div>
            <p className="text-xs font-medium text-gray-500">Warten auf Gegner</p>
            <p className="mt-1 text-base font-bold text-gray-900">
              {data.waitingForOpponentsMatches}
            </p>
          </div>
          <div>
            <p className="text-xs font-medium text-gray-500">Ohne Board</p>
            <p className="mt-1 text-base font-bold text-gray-900">
              {data.matchesWithoutBoard}
            </p>
          </div>
          <div>
            <p className="text-xs font-medium text-gray-500">Freilose (Byes)</p>
            <p className="mt-1 text-base font-bold text-purple-700">
              {data.byeMatches}
            </p>
          </div>
          <div>
            <p className="text-xs font-medium text-gray-500">
              Ausstehende Begegnungen
            </p>
            <p className="mt-1 text-base font-bold text-gray-900">
              {data.pendingEncounters}
            </p>
          </div>
        </div>
      </div>

      {data.totalEncounters === 0 && (
        <div className="flex items-start gap-3 rounded-xl border border-blue-200 bg-blue-50 p-4 text-sm text-blue-800">
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
          <p>In diesem Bracket sind noch keine Matches vorhanden.</p>
        </div>
      )}

      {/* Spieler mit den meisten Siegen im Bracket */}
      <section className="rounded-xl border border-gray-200 bg-white p-5 shadow-sm">
        <div className="flex items-center gap-2">
          <Trophy className="h-4 w-4 text-green-600" aria-hidden="true" />
          <h3 className="text-sm font-semibold text-gray-900">
            Spieler mit den meisten Siegen in diesem Bracket
          </h3>
        </div>
        {data.topWinners.length === 0 ? (
          <p className="mt-3 text-sm text-gray-500">
            In diesem Bracket wurden noch keine regulären Siege erspielt.
          </p>
        ) : (
          <div className="mt-3 flex flex-wrap gap-2">
            {data.topWinners.map((player) => (
              <div
                key={player.tournamentPlayerId}
                className="inline-flex items-center gap-2 rounded-lg border border-green-200 bg-green-50 px-3 py-1.5 text-xs font-semibold text-green-800"
              >
                <span>{player.playerName}</span>
                <span className="rounded-full bg-white px-2 py-0.5 text-green-700">
                  {player.wins} {player.wins === 1 ? "Sieg" : "Siege"} ·{" "}
                  {formatPercent(player.winRate)}
                </span>
              </div>
            ))}
          </div>
        )}
      </section>

      {/* Spielertabelle Bracket */}
      <PlayerStatisticsTable
        players={data.players}
        title={`Teilnehmer · ${data.bracketName}`}
        subtitle="Leistungsübersicht der bereits diesem Bracket zugeordneten Spieler."
        emptyMessage="Diesem Bracket sind noch keine Spieler zugeordnet (Begegnungen warten auf Sieger aus vorherigen Runden)."
        showGroupColumn={true}
        showQualifiedBadge={false}
        showByesColumn={true}
      />
    </div>
  );
}
