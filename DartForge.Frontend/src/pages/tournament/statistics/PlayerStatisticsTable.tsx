import type { PlayerStatisticsDto } from "../../../dtos/statistics/TournamentStatisticsDto";
import {
  formatDecimal,
  formatPercent,
  formatSignedNumber,
} from "../../../utils/formatStatistics";

interface PlayerStatisticsTableProps {
  players: PlayerStatisticsDto[];
  title: string;
  subtitle?: string;
  emptyMessage?: string;
  showGroupColumn?: boolean;
  showQualifiedBadge?: boolean;
  showByesColumn?: boolean;
}

export function PlayerStatisticsTable({
  players,
  title,
  subtitle,
  emptyMessage = "Noch keine Spielerdaten vorhanden.",
  showGroupColumn = true,
  showQualifiedBadge = true,
  showByesColumn = false,
}: PlayerStatisticsTableProps) {
  const hasAnyByes = showByesColumn && players.some((p) => p.byes > 0);

  return (
    <section className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm">
      <div className="flex flex-col gap-1 border-b border-gray-200 px-6 py-5 sm:flex-row sm:items-center sm:justify-between sm:px-8">
        <div>
          <h2 className="text-lg font-semibold text-gray-900">{title}</h2>
          {subtitle && <p className="mt-0.5 text-sm text-gray-500">{subtitle}</p>}
        </div>
        <span className="text-xs font-medium text-gray-500">
          {players.length} Spieler
        </span>
      </div>

      {players.length === 0 ? (
        <div className="px-6 py-10 text-center text-sm text-gray-500">
          {emptyMessage}
        </div>
      ) : (
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-gray-200 text-left text-sm">
            <thead className="bg-gray-50 text-xs font-semibold uppercase tracking-wide text-gray-500">
              <tr>
                <th className="px-4 py-3 sm:pl-8">#</th>
                <th className="px-4 py-3">Spieler</th>
                {showGroupColumn && <th className="px-4 py-3">Gruppe</th>}
                <th className="px-4 py-3 text-right">Spiele</th>
                <th className="px-4 py-3 text-right">Siege</th>
                <th className="px-4 py-3 text-right">Niederl.</th>
                {hasAnyByes && (
                  <th className="px-4 py-3 text-right">Freilose</th>
                )}
                <th className="px-4 py-3 text-right">Siegquote</th>
                <th className="px-4 py-3 text-right">Legs</th>
                <th className="px-4 py-3 text-right">Diff</th>
                <th className="px-4 py-3 text-right sm:pr-8">Ø Legs</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 bg-white">
              {players.map((player, index) => (
                <tr
                  key={player.tournamentPlayerId}
                  className="transition hover:bg-gray-50"
                >
                  <td className="whitespace-nowrap px-4 py-3 font-medium text-gray-400 sm:pl-8">
                    {index + 1}
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="font-medium text-gray-900">
                        {player.playerName}
                      </span>
                      {showQualifiedBadge && player.isQualifiedForKnockout && (
                        <span className="rounded-full bg-green-50 px-2 py-0.5 text-[11px] font-semibold text-green-700">
                          K.-o.
                        </span>
                      )}
                    </div>
                  </td>
                  {showGroupColumn && (
                    <td className="whitespace-nowrap px-4 py-3">
                      {player.groupName ? (
                        <span className="rounded-full bg-gray-100 px-2.5 py-0.5 text-xs font-medium text-gray-700">
                          {player.groupName}
                        </span>
                      ) : (
                        <span className="text-xs text-gray-400">—</span>
                      )}
                    </td>
                  )}
                  <td className="whitespace-nowrap px-4 py-3 text-right font-medium text-gray-900">
                    {player.matchesPlayed}
                    {player.openMatches > 0 && (
                      <span className="ml-1 text-xs font-normal text-gray-400">
                        (+{player.openMatches})
                      </span>
                    )}
                  </td>
                  <td className="whitespace-nowrap px-4 py-3 text-right font-semibold text-green-700">
                    {player.wins}
                  </td>
                  <td className="whitespace-nowrap px-4 py-3 text-right text-gray-600">
                    {player.losses}
                  </td>
                  {hasAnyByes && (
                    <td className="whitespace-nowrap px-4 py-3 text-right text-purple-700">
                      {player.byes > 0 ? player.byes : "—"}
                    </td>
                  )}
                  <td className="whitespace-nowrap px-4 py-3 text-right font-semibold text-gray-900">
                    {player.matchesPlayed > 0
                      ? formatPercent(player.winRate)
                      : "—"}
                  </td>
                  <td className="whitespace-nowrap px-4 py-3 text-right text-gray-700">
                    {player.legsWon} : {player.legsLost}
                  </td>
                  <td
                    className={`whitespace-nowrap px-4 py-3 text-right font-semibold ${
                      player.legDifference > 0
                        ? "text-green-700"
                        : player.legDifference < 0
                          ? "text-red-600"
                          : "text-gray-500"
                    }`}
                  >
                    {formatSignedNumber(player.legDifference)}
                  </td>
                  <td className="whitespace-nowrap px-4 py-3 text-right text-gray-600 sm:pr-8">
                    {player.matchesPlayed > 0
                      ? formatDecimal(player.averageLegsWonPerMatch)
                      : "—"}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
