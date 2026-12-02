import axios from "axios";
import { RefreshCw } from "lucide-react";
import { useCallback, useEffect, useState } from "react";
import { Link, useParams } from "react-router";
import Header from "../../components/Header";
import type {
  BracketStatisticsDto,
  GroupStatisticsDto,
  TournamentStatisticsDto,
} from "../../dtos/statistics/TournamentStatisticsDto";
import { TournamentMode } from "../../enums/TournamentMode";
import {
  tournamentStatusClasses,
  tournamentStatusLabels,
} from "../../enums/TournamentStatus";
import {
  getBracketStatistics,
  getGroupStatistics,
  getTournamentStatistics,
} from "../../services/tournamentStatisticsService";
import { getApiErrorMessage } from "../../utils/apiError";
import { formatDate } from "../../utils/formatDate";
import { BracketStatistics } from "./statistics/BracketStatistics";
import { GroupStatistics } from "./statistics/GroupStatistics";
import { StatisticsOverview } from "./statistics/StatisticsOverview";
import {
  StatisticsSelector,
  type StatisticsViewMode,
} from "./statistics/StatisticsSelector";

function isRequestAborted(error: unknown): boolean {
  if (axios.isCancel(error)) {
    return true;
  }
  return error instanceof DOMException && error.name === "AbortError";
}

export function TournamentStatisticsPage() {
  const { id } = useParams();
  const tournamentId = Number(id);
  const isValidTournamentId =
    Number.isInteger(tournamentId) && tournamentId > 0;

  if (!isValidTournamentId) {
    return (
      <div className="min-h-screen bg-gray-50">
        <Header />
        <main className="mx-auto max-w-4xl px-4 py-10">
          <div className="rounded-xl border border-red-500/20 bg-red-500/10 p-5 text-sm text-red-600">
            Ungültige Turnier-ID.
          </div>
          <div className="mt-4">
            <Link
              to="/tournaments"
              className="text-sm font-medium text-blue-600 hover:text-blue-700"
            >
              ← Zurück zu den Turnieren
            </Link>
          </div>
        </main>
      </div>
    );
  }

  return (
    <TournamentStatisticsContent
      key={tournamentId}
      tournamentId={tournamentId}
    />
  );
}

function TournamentStatisticsContent({
  tournamentId,
}: {
  tournamentId: number;
}) {
  const [viewMode, setViewMode] = useState<StatisticsViewMode>("overall");
  const [overallStats, setOverallStats] =
    useState<TournamentStatisticsDto | null>(null);
  const [groupStatsById, setGroupStatsById] = useState<
    Record<number, GroupStatisticsDto>
  >({});
  const [bracketStatsById, setBracketStatsById] = useState<
    Record<number, BracketStatisticsDto>
  >({});

  const [selectedGroupId, setSelectedGroupId] = useState<number | null>(null);
  const [selectedBracketId, setSelectedBracketId] = useState<number | null>(
    null,
  );

  const [loadingOverall, setLoadingOverall] = useState(true);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [overallError, setOverallError] = useState<string | null>(null);
  const [detailError, setDetailError] = useState<string | null>(null);
  const [reloadNonce, setReloadNonce] = useState(0);

  useEffect(() => {
    const controller = new AbortController();

    async function loadOverall() {
      try {
        setLoadingOverall(true);
        setOverallError(null);
        const data = await getTournamentStatistics(
          tournamentId,
          controller.signal,
        );
        setOverallStats(data);

        setSelectedGroupId((current) => {
          if (current !== null && data.groups.some((g) => g.id === current)) {
            return current;
          }
          const preferred =
            data.groups.find((g) => !g.isTiebreaker) ?? data.groups[0];
          return preferred ? preferred.id : null;
        });

        setSelectedBracketId((current) => {
          if (current !== null && data.brackets.some((b) => b.id === current)) {
            return current;
          }
          return data.brackets[0]?.id ?? null;
        });
      } catch (err) {
        if (isRequestAborted(err)) {
          return;
        }
        console.error(err);
        setOverallError(
          getApiErrorMessage(
            err,
            "Die Turnierstatistiken konnten nicht geladen werden.",
          ),
        );
      } finally {
        if (!controller.signal.aborted) {
          setLoadingOverall(false);
        }
      }
    }

    void loadOverall();

    return () => {
      controller.abort();
    };
  }, [tournamentId, reloadNonce]);

  useEffect(() => {
    if (
      viewMode !== "groups" ||
      selectedGroupId === null ||
      groupStatsById[selectedGroupId]
    ) {
      return;
    }

    const controller = new AbortController();
    const groupIdToLoad = selectedGroupId;

    async function loadGroup() {
      try {
        setLoadingDetail(true);
        setDetailError(null);
        const data = await getGroupStatistics(
          tournamentId,
          groupIdToLoad,
          controller.signal,
        );
        setGroupStatsById((prev) => ({ ...prev, [groupIdToLoad]: data }));
      } catch (err) {
        if (isRequestAborted(err)) {
          return;
        }
        console.error(err);
        setDetailError(
          getApiErrorMessage(
            err,
            "Die Gruppenstatistik konnte nicht geladen werden.",
          ),
        );
      } finally {
        if (!controller.signal.aborted) {
          setLoadingDetail(false);
        }
      }
    }

    void loadGroup();

    return () => {
      controller.abort();
    };
  }, [tournamentId, viewMode, selectedGroupId, groupStatsById]);

  useEffect(() => {
    if (
      viewMode !== "brackets" ||
      selectedBracketId === null ||
      bracketStatsById[selectedBracketId]
    ) {
      return;
    }

    const controller = new AbortController();
    const bracketIdToLoad = selectedBracketId;

    async function loadBracket() {
      try {
        setLoadingDetail(true);
        setDetailError(null);
        const data = await getBracketStatistics(
          tournamentId,
          bracketIdToLoad,
          controller.signal,
        );
        setBracketStatsById((prev) => ({ ...prev, [bracketIdToLoad]: data }));
      } catch (err) {
        if (isRequestAborted(err)) {
          return;
        }
        console.error(err);
        setDetailError(
          getApiErrorMessage(
            err,
            "Die Bracket-Statistik konnte nicht geladen werden.",
          ),
        );
      } finally {
        if (!controller.signal.aborted) {
          setLoadingDetail(false);
        }
      }
    }

    void loadBracket();

    return () => {
      controller.abort();
    };
  }, [tournamentId, viewMode, selectedBracketId, bracketStatsById]);

  const handleChangeViewMode = useCallback((mode: StatisticsViewMode) => {
    setDetailError(null);
    setViewMode(mode);
  }, []);

  const handleSelectGroup = useCallback((groupId: number) => {
    setDetailError(null);
    setSelectedGroupId(groupId);
  }, []);

  const handleSelectBracket = useCallback((bracketId: number) => {
    setDetailError(null);
    setSelectedBracketId(bracketId);
  }, []);

  const handleRefresh = useCallback(() => {
    setDetailError(null);
    if (viewMode === "groups" && selectedGroupId !== null) {
      setGroupStatsById((prev) => {
        const next = { ...prev };
        delete next[selectedGroupId];
        return next;
      });
      return;
    }

    if (viewMode === "brackets" && selectedBracketId !== null) {
      setBracketStatsById((prev) => {
        const next = { ...prev };
        delete next[selectedBracketId];
        return next;
      });
      return;
    }

    setGroupStatsById({});
    setBracketStatsById({});
    setReloadNonce((n) => n + 1);
  }, [viewMode, selectedGroupId, selectedBracketId]);

  const activeGroupStats =
    selectedGroupId !== null ? groupStatsById[selectedGroupId] : undefined;
  const activeBracketStats =
    selectedBracketId !== null
      ? bracketStatsById[selectedBracketId]
      : undefined;

  return (
    <div className="min-h-screen bg-gray-50">
      <Header />

      <main className="mx-auto w-full max-w-6xl px-4 py-10 sm:px-6 lg:px-8">
        <div className="mb-6 flex flex-wrap items-center justify-between gap-3">
          <Link
            to={`/tournaments/${tournamentId}/manage`}
            className="text-sm font-medium text-blue-600 hover:text-blue-700"
          >
            ← Zurück zur Turnierverwaltung
          </Link>

          <button
            type="button"
            onClick={handleRefresh}
            disabled={loadingOverall || loadingDetail}
            className="inline-flex items-center gap-1.5 rounded-lg border border-gray-300 bg-white px-3 py-1.5 text-xs font-semibold text-gray-700 shadow-sm transition hover:bg-gray-50 disabled:cursor-not-allowed disabled:opacity-60"
          >
            <RefreshCw
              className={`h-3.5 w-3.5 ${
                loadingOverall || loadingDetail ? "animate-spin" : ""
              }`}
              aria-hidden="true"
            />
            Aktualisieren
          </button>
        </div>

        {loadingOverall && !overallStats ? (
          <div className="rounded-xl border border-gray-200 bg-white p-12 text-center shadow-sm">
            <div className="mx-auto h-8 w-8 animate-spin rounded-full border-4 border-blue-600 border-t-transparent" />
            <p className="mt-3 text-sm text-gray-500">
              Statistiken werden geladen...
            </p>
          </div>
        ) : overallError ? (
          <div className="rounded-xl border border-red-500/20 bg-red-500/10 p-6">
            <p className="text-sm font-medium text-red-700">{overallError}</p>
            <div className="mt-4 flex flex-wrap gap-3">
              <button
                type="button"
                onClick={handleRefresh}
                className="rounded-lg bg-red-600 px-3.5 py-2 text-xs font-semibold text-white transition hover:bg-red-700"
              >
                Erneut versuchen
              </button>
              <Link
                to="/tournaments"
                className="rounded-lg border border-gray-300 bg-white px-3.5 py-2 text-xs font-semibold text-gray-700 transition hover:bg-gray-50"
              >
                Zu meinen Turnieren
              </Link>
            </div>
          </div>
        ) : overallStats ? (
          <>
            {/* Turnier-Kopfzeile */}
            <header className="mb-6 rounded-xl border border-gray-200 bg-white px-6 py-5 shadow-sm sm:px-8">
              <div className="flex flex-wrap items-center gap-2.5">
                <h1 className="text-2xl font-bold tracking-tight text-gray-900 sm:text-3xl">
                  {overallStats.overview.tournamentName} · Statistiken
                </h1>
                <span
                  className={`rounded-full px-2.5 py-1 text-xs font-semibold ${tournamentStatusClasses[overallStats.overview.tournamentStatus]}`}
                >
                  {
                    tournamentStatusLabels[
                      overallStats.overview.tournamentStatus
                    ]
                  }
                </span>
              </div>
              <p className="mt-1.5 text-sm text-gray-500">
                Start: {formatDate(overallStats.overview.startDate)}
                {overallStats.overview.mode !== null
                  ? ` · ${
                      overallStats.overview.mode ===
                      TournamentMode.GroupStageandKnockout
                        ? "Gruppenphase & K.-o."
                        : "Gruppenphase"
                    }`
                  : ""}
              </p>
            </header>

            <StatisticsSelector
              viewMode={viewMode}
              onChangeViewMode={handleChangeViewMode}
              groups={overallStats.groups}
              selectedGroupId={selectedGroupId}
              onSelectGroup={handleSelectGroup}
              brackets={overallStats.brackets}
              selectedBracketId={selectedBracketId}
              onSelectBracket={handleSelectBracket}
            />

            {viewMode === "overall" && (
              <StatisticsOverview data={overallStats} />
            )}

            {viewMode === "groups" &&
              overallStats.groups.length > 0 &&
              (detailError ? (
                <div className="rounded-xl border border-red-500/20 bg-red-500/10 p-5 text-sm text-red-700">
                  <p>{detailError}</p>
                  <button
                    type="button"
                    onClick={handleRefresh}
                    className="mt-3 rounded-lg bg-red-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-red-700"
                  >
                    Erneut laden
                  </button>
                </div>
              ) : loadingDetail && !activeGroupStats ? (
                <div className="rounded-xl border border-gray-200 bg-white p-10 text-center text-sm text-gray-400 shadow-sm">
                  Gruppenstatistik wird geladen...
                </div>
              ) : activeGroupStats ? (
                <GroupStatistics data={activeGroupStats} />
              ) : null)}

            {viewMode === "brackets" &&
              overallStats.brackets.length > 0 &&
              (detailError ? (
                <div className="rounded-xl border border-red-500/20 bg-red-500/10 p-5 text-sm text-red-700">
                  <p>{detailError}</p>
                  <button
                    type="button"
                    onClick={handleRefresh}
                    className="mt-3 rounded-lg bg-red-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-red-700"
                  >
                    Erneut laden
                  </button>
                </div>
              ) : loadingDetail && !activeBracketStats ? (
                <div className="rounded-xl border border-gray-200 bg-white p-10 text-center text-sm text-gray-400 shadow-sm">
                  Bracket-Statistik wird geladen...
                </div>
              ) : activeBracketStats ? (
                <BracketStatistics data={activeBracketStats} />
              ) : null)}
          </>
        ) : null}
      </main>
    </div>
  );
}
