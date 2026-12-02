import { useEffect, useState } from "react";
import { MatchStatus, matchStatusLabel } from "../../enums/MatchStatus";
import { getBoardForAccess as getBoard } from "../../services/boardAccessService";
import { formatTime } from "../../utils/formatTime";
import { formatPlayerDisplayName } from "../../utils/formatPlayerName";
import type { BoardDto } from "../../dtos/board/BoardDto";
import type { MatchDto } from "../../dtos/match/MatchDto";

interface DashboardMatchProps {
  match: MatchDto;
  index?: number;
  isTiebreakerMatch?: boolean;
}

export function DashboardMatch({
  match,
  isTiebreakerMatch = false,
}: DashboardMatchProps) {
  const firstParticipant = match.participants?.[0];
  const secondParticipant = match.participants?.[1];

  const [fetchedBoard, setFetchedBoard] = useState<BoardDto | null>(null);

  const playerName = (matchParticipantIndex: number): string => {
    const participant = match.participants?.[matchParticipantIndex];

    if (participant?.playerName && participant.playerName.trim().length > 0) {
      return participant.playerName;
    }

    const player = participant?.tournamentPlayer?.player;
    if (player) {
      return formatPlayerDisplayName(player, "TBD");
    }

    if (
      !participant &&
      match.status === MatchStatus.Completed &&
      match.participants?.length === 1
    ) {
      return "Freilos";
    }

    return "TBD";
  };

  useEffect(() => {
    let isCancelled = false;

    const loadBoard = async () => {
      if (match.boardId != null && !match.boardLabel) {
        try {
          const boardFromMatch = await getBoard(match.boardId);
          if (!isCancelled) {
            setFetchedBoard(boardFromMatch);
          }
        } catch {
          if (!isCancelled) {
            setFetchedBoard(null);
          }
        }
      }
    };

    void loadBoard();

    return () => {
      isCancelled = true;
    };
  }, [match.boardId, match.boardLabel]);

  const effectiveBoardLabel =
    match.boardId == null
      ? null
      : match.boardLabel || fetchedBoard?.label || `#${match.boardId}`;

  return (
    <div className="grid gap-4 px-6 py-4 sm:grid-cols-[110px_minmax(0,1fr)_110px_110px] sm:items-center sm:px-8">
      <div>
        <div className="flex flex-wrap items-center gap-1.5">
          <p className="text-sm font-semibold text-gray-900">Match {match.id}</p>
          {(isTiebreakerMatch || match.status === MatchStatus.Tiebreaker) && (
            <span className="rounded-full bg-purple-50 px-2 py-0.5 text-[10px] font-semibold text-purple-700">
              Tiebreaker
            </span>
          )}
        </div>
        <p className="mt-1 text-xs text-gray-500">
          {match.plannedStart ? `${formatTime(match.plannedStart)} Uhr` : ""}
        </p>
      </div>

      <div className="min-w-0">
        <div className="grid gap-3 sm:grid-cols-[minmax(0,1fr)_auto_minmax(0,1fr)] sm:items-center">
          <div className="min-w-0">
            <p
              className={`truncate text-sm font-medium ${
                firstParticipant?.isWinner ? "text-green-600" : "text-gray-900"
              }`}
            >
              {playerName(0)}
            </p>
          </div>

          <span className="whitespace-nowrap text-sm font-bold text-gray-900">
            {match.participants?.[0]?.score ?? 0} :{" "}
            {match.participants?.[1]?.score ?? 0}
          </span>

          <div className="min-w-0 sm:text-right">
            <p
              className={`truncate text-sm font-medium ${
                secondParticipant?.isWinner ? "text-green-600" : "text-gray-900"
              }`}
            >
              {playerName(1)}
            </p>
          </div>
        </div>
      </div>

      <div className="text-sm font-medium text-gray-600 sm:text-center">
        {effectiveBoardLabel ? `Board ${effectiveBoardLabel}` : "Kein Board"}
      </div>

      <div className="sm:text-right">
        <span
          className={`inline-flex rounded-full px-2.5 py-1 text-xs font-medium ${
            match.status === MatchStatus.InProgress
              ? "bg-amber-50 text-amber-700"
              : match.status === MatchStatus.Completed
                ? "bg-green-50 text-green-700"
                : match.status === MatchStatus.Cancelled
                  ? "bg-red-50 text-red-700"
                  : match.status === MatchStatus.Tiebreaker
                    ? "bg-purple-50 text-purple-700"
                    : "bg-blue-50 text-blue-700"
          }`}
        >
          {matchStatusLabel(match.status)}
        </span>
      </div>
    </div>
  );
}
